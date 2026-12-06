using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace ForestSurvival
{
    // One simulation on the host. The support player's camera and weapon use that same world.
    public sealed class LanCoop : MonoBehaviour
    {
        const int Port = 27817, Width = 640, Height = 360;
        const byte Version = 1;
        public bool Open;
        public bool PlayingAsGuest => connected && !host;
        string address = "127.0.0.1", status = "";
        TouchScreenKeyboard addressKeyboard;
        TcpListener listener;
        TcpClient socket;
        ForestRound round;
        CharacterController support;
        GameObject body, hostStandIn;
        Camera eyes;
        RenderTexture target;
        Texture2D pixels;
        bool host, connected, busy, oldBackground;
        float yaw, pitch, fall, nextShot, lastInput;
        Vector2 movement;
        bool trigger, guestShotPending;
        int generation;
        byte bossPercent = 255, state;
        static string L(string en,string vi) => GameLanguage.Choose(en,vi);

        void Awake() { round=GetComponent<ForestRound>(); oldBackground=Application.runInBackground; }

        public void DrawLobby(float width,float height)
        {
            if(connected && !host)return;
            GUILayout.BeginArea(new Rect(width/2-215,height/2-130,430,260),GUI.skin.box);
            GUILayout.Label("BLOODWOOD   /   LAN CO-OP");
            GUILayout.Label(L("Host IPv4 address","Địa chỉ IPv4 của máy chủ"));
            GUI.enabled=!busy;
            if (GameplayInput.Mobile)
            {
                if (GUILayout.Button(address, GUILayout.Height(34)) && addressKeyboard == null)
                    addressKeyboard = TouchScreenKeyboard.Open(address, TouchScreenKeyboardType.NumbersAndPunctuation,
                        autocorrection: false, multiline: false, secure: false, alert: false, textPlaceholder: "", characterLimit: 45);
            }
            else address = GUILayout.TextField(address, 45);
            if(GUILayout.Button(L("Host game","Tạo phòng"),GUILayout.Height(40))) Host();
            if(GUILayout.Button(L("Join game","Vào phòng"),GUILayout.Height(40))) Join();
            GUI.enabled=true;
            if(GUILayout.Button(L("Back","Quay lại"))) { Close();Open=false; }
            GUILayout.Label(status);
            GUILayout.EndArea();
        }

        void Host() { BeginHost(false); }

        async void BeginHost(bool reconnect)
        {
            int ticket=++generation;
            try {
                host=true;busy=true;Application.runInBackground=true;
                listener=new TcpListener(IPAddress.Any,Port);
                listener.Start(1);
                status=L("Waiting on TCP port ","Đang chờ ở cổng TCP ")+Port;
                var accepted=await listener.AcceptTcpClientAsync();
                if(ticket!=generation){accepted.Close();return;}
                socket=accepted;
                listener.Stop();listener=null;
                Configure();
                var stream=socket.GetStream();
                var input=new byte[6];
                await Read(stream,input);
                if(input[0]!=Version)throw new IOException("Protocol mismatch");
                CreateSupport();
                connected=true;
                if(!reconnect)round.Menu.Resume();
                while(ticket==generation) {
                    if(input[0]!=Version)throw new IOException("Protocol mismatch");
                    movement=Vector2.ClampMagnitude(new Vector2(input[1]-1,input[2]-1),1);
                    yaw=input[3]*360f/255; pitch=input[4]*170f/255-85;
                    trigger=input[5]==1;lastInput=Time.unscaledTime;
                    byte[] frame=Capture();
                    var header=BitConverter.GetBytes(frame.Length);
                    await stream.WriteAsync(header,0,4);
                    await stream.WriteAsync(new byte[]{state,bossPercent},0,2);
                    await stream.WriteAsync(frame,0,frame.Length);
                    await Read(stream,input);
                }
            } catch(Exception e) { Failed(ticket,e); }
        }

        async void Join()
        {
            if(!IPAddress.TryParse(address.Trim(),out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork) {
                status=L("Enter the host IPv4 address","Nhập địa chỉ IPv4 của máy chủ");return;
            }
            int ticket=++generation;
            try {
                host=false;busy=true;Application.runInBackground=true;
                status=L("Connecting…","Đang kết nối…");
                socket=new TcpClient();
                var connect=socket.ConnectAsync(ip,Port);
                if(await Task.WhenAny(connect,Task.Delay(7000))!=connect)throw new IOException("Connection timed out");
                await connect;
                if(ticket!=generation)return;
                Configure();connected=true;status="";
                if (!GameplayInput.Mobile) { Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false; }
                pixels=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                var stream=socket.GetStream();
                while(ticket==generation) {
                    Vector2 move = GameplayInput.Move;
                    bool fire = GameplayInput.Fire || guestShotPending;
                    guestShotPending = false;
                    var packet=new byte[]{Version,(byte)(1+Mathf.RoundToInt(move.x)),
                        (byte)(1+Mathf.RoundToInt(move.y)),(byte)(Mathf.Repeat(yaw,360)*255/360),
                        (byte)((pitch+85)*255/170),(byte)(fire?1:0)};
                    await stream.WriteAsync(packet,0,packet.Length);
                    var header=new byte[6];await Read(stream,header);
                    int length=BitConverter.ToInt32(header,0);
                    if(length<=0 || length>Width*Height*3)throw new IOException("Invalid frame");
                    var data=new byte[length];await Read(stream,data);
                    if(ticket!=generation)return;
                    if(!pixels.LoadImage(data))throw new IOException("Invalid image");
                    state=header[4];bossPercent=header[5];
                    await Task.Delay(60);
                }
            } catch(Exception e) { Failed(ticket,e); }
        }

        static async Task Read(NetworkStream stream,byte[] buffer)
        {
            int offset=0;
            while(offset<buffer.Length) {
                int n=await stream.ReadAsync(buffer,offset,buffer.Length-offset);
                if(n==0)throw new EndOfStreamException("Peer disconnected");
                offset+=n;
            }
        }
        void Configure(){socket.NoDelay=true;socket.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.KeepAlive,true);}

        void CreateSupport()
        {
            var actor=new GameObject("LAN support");
            actor.transform.SetParent(transform,false);
            actor.transform.position=round.player.transform.position+round.player.transform.right*1.5f;
            support=actor.AddComponent<CharacterController>();support.height=1.8f;support.radius=.32f;support.center=Vector3.up*.9f;
            body=Instantiate(Resources.Load<GameObject>("Characters/Strongman"),actor.transform,false);
            foreach(var t in body.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            foreach(var c in body.GetComponentsInChildren<Collider>(true))c.enabled=false;
            hostStandIn=Instantiate(round.player.GetComponent<PlayerAppearance>().Model,round.player.transform,false);
            foreach(var t in hostStandIn.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            foreach(var c in hostStandIn.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var r in hostStandIn.GetComponentsInChildren<Renderer>(true))r.enabled=true;
            hostStandIn.SetActive(false);
            eyes=new GameObject("Support camera").AddComponent<Camera>();
            eyes.transform.SetParent(actor.transform,false);eyes.CopyFrom(round.player.view);eyes.enabled=false;
            eyes.transform.localPosition=Vector3.up*1.58f;
            target=new RenderTexture(Width,Height,16);eyes.targetTexture=target;eyes.aspect=(float)Width/Height;
            pixels=new Texture2D(Width,Height,TextureFormat.RGB24,false);
        }

        byte[] Capture()
        {
            var previous=RenderTexture.active;
            try {
                body.SetActive(false);hostStandIn.SetActive(true);
                eyes.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                return pixels.EncodeToJPG(65);
            } finally {RenderTexture.active=previous;body.SetActive(true);hostStandIn.SetActive(false);}
        }

        void Update()
        {
            if (addressKeyboard != null)
            {
                if (addressKeyboard.status == TouchScreenKeyboard.Status.Done) address = addressKeyboard.text;
                if (addressKeyboard.status != TouchScreenKeyboard.Status.Visible) addressKeyboard = null;
            }
            if(!connected)return;
            if(!host) {
                if(GameplayInput.Down(KeyCode.Escape)){Close();return;}
                if (GameplayInput.Mobile && GameplayInput.FireDown) guestShotPending = true;
                Vector2 look = GameplayInput.Look;
                yaw += look.x * 2.6f;
                pitch = Mathf.Clamp(pitch - look.y * 2.6f, -85, 85);
                return;
            }
            state=(byte)(round.Expedition!=null && round.Expedition.Rescued?2:round.finished || round.player.health<=0?3:round.SimulationRunning?0:1);
            var director=round.NightDirector;
            bossPercent=director.SpiderBoss!=null?(byte)Mathf.RoundToInt(100*director.SpiderBoss.HealthFraction):
                director.Boss!=null?(byte)Mathf.RoundToInt(100*director.Boss.HealthFraction):(byte)255;
            if(state!=0)return;
            // Follow the host across the underground scene transition.
            if(Mathf.Abs(support.transform.position.y-round.player.transform.position.y)>30){
                support.enabled=false;support.transform.position=round.player.transform.position+Vector3.right;support.enabled=true;fall=0;
            }
            bool fresh=Time.unscaledTime-lastInput<.6f;
            support.transform.rotation=Quaternion.Euler(0,yaw,0);
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
            fall=support.isGrounded?-2:Mathf.Max(-30,fall-20*Time.deltaTime);
            Vector3 walk=fresh?support.transform.TransformDirection(new Vector3(movement.x,0,movement.y))*4.3f:Vector3.zero;
            support.Move((walk+Vector3.up*fall)*Time.deltaTime);
            if(!fresh || !trigger || Time.time<nextShot)return;
            nextShot=Time.time+.25f;
            var ray=new Ray(eyes.transform.position,eyes.transform.forward);
            var end=ray.GetPoint(85);
            if(Physics.Raycast(ray,out var hit,85,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                end=hit.point;
                hit.collider.GetComponentInParent<ForestEnemy>()?.TakeDamage(18,end);
                hit.collider.GetComponentInParent<SpiderBossCombat>()?.TakeDamage(18,end);
            }
            round.Tracer(ray.origin,end);
        }

        void OnGUI()
        {
            if(!connected || host)return;
            GUI.depth=-1000;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),pixels,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(Screen.width/2-4,Screen.height/2-10,20,24),"+");
            string label=state==1?"PAUSED":state==2?"EMMA RESCUED":state==3?"RUN ENDED":"SUPPORT";
            string controls = GameplayInput.Mobile ? "" : "   |   WASD   •   LMB   •   Esc";
            Rect safe = Screen.safeArea;
            GUI.Box(new Rect(safe.xMin + 10, Screen.height - safe.yMax + 10, 320, 42),
                label + controls + (bossPercent<=100?"   |   Boss "+bossPercent+"%":""));
            if (GameplayInput.Mobile) GameplayInput.Draw(null);
        }
        void Failed(int ticket,Exception e)
        {
            if(ticket!=generation)return;
            bool reopen=host && connected && round!=null && !round.finished && round.player.health>0;
            Close();status=e.GetBaseException().Message;
            if(reopen){ BeginHost(true); return; }
            if(host && round!=null)Debug.Log("LAN: "+status);
        }
        void Close()
        {
            if (addressKeyboard != null) { addressKeyboard.active = false; addressKeyboard = null; }
            guestShotPending = false;
            generation++;socket?.Close();socket=null;listener?.Stop();listener=null;
            if(support!=null)Destroy(support.gameObject);
            if(hostStandIn!=null)Destroy(hostStandIn);
            if(target!=null){target.Release();Destroy(target);}
            if(pixels!=null)Destroy(pixels);
            if(!host && connected){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            connected=false;busy=false;Application.runInBackground=oldBackground;
        }
        void OnDestroy(){Close();}
    }
}
