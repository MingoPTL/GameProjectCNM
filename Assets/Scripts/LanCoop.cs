using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    // One simulation on the host. The support player's camera and weapon use that same world.
    public sealed class LanCoop : MonoBehaviour
    {
        const int Port = 27817, LegacyWidth = 640, LegacyHeight = 360, Width = 960, Height = 540;
        const float ConnectTimeout = 8f, StreamTimeout = 35f, FrameInterval = 1f / 24f;
        const byte LegacyVersion = 1, HdVersion = 2, Version = LanLiveStream.Version;
        public bool Open { get; private set; }
        public bool PlayingAsGuest => connected && !host;
        public bool GuestControlsActive => PlayingAsGuest && !guestPaused && !appPaused;
        public bool UsingLiveControls => PlayingAsGuest && live != null;
        string address, status;
        TouchScreenKeyboard addressKeyboard;
        LanRoomDiscovery discovery;
        Vector2 roomScroll;
        TcpListener listener;
        TcpClient socket;
        ForestRound round;
        CharacterController support;
        GameObject body, hostStandIn;
        Camera eyes;
        RenderTexture target;
        readonly Dictionary<RenderTexture, int> pendingReadbacks = new Dictionary<RenderTexture, int>();
        Texture2D pixels;
        LanLiveStream live;
        Task inputWrite;
        readonly byte[] liveInput = new byte[6];
        bool host, connected, busy, oldBackground, roundStarted;
        bool useAsyncReadback;
        bool guestPaused, appPaused, jumping, reloadRequested, flashlightRequested, lightOn;
        byte controls, queuedControls;
        float yaw, pitch, fall, nextShot, lastInput, deadline, connectedAt, nextInput;
        float stamina, reloadUntil;
        int magazine, previousSleepTimeout, retries;
        bool restoreSleepTimeout;
        byte missionPhase, baleHealth, staminaPercent, reloadPercent;
        GameObject supportLamp;
        Vector2 movement;
        bool trigger, guestShotPending;
        int generation;
        byte bossPercent = 255, state;
        static string L(string en,string vi) => GameLanguage.Choose(en,vi);

        void Awake()
        {
            round = GetComponent<ForestRound>();
            address = PlayerPrefs.GetString("Bloodwood.LanHost", "");
        }

        public void OpenLobby()
        {
            Open = true;
            status = "";
            StartDiscovery(false);
        }

        public void DrawLobby(float width,float height)
        {
            if (PlayingAsGuest) return;
            GUILayout.BeginArea(new Rect(width / 2 - 295, height / 2 - 230, 590, 460), GUI.skin.box);
            GUILayout.Label(L("LAN CO-OP", "CHƠI CO-OP QUA LAN"));
            GUILayout.Label(L("Connect both devices to the same Wi-Fi or hotspot.",
                "Kết nối hai máy vào cùng Wi-Fi hoặc điểm phát sóng."));
            bool create = false;
            IPAddress join = null;
            if (!busy)
            {
                create = GUILayout.Button(L("Host game", "Tạo phòng"), GUILayout.Height(46));
                join = DrawJoin();
            }
            if (busy && host && listener != null)
            {
                var addresses = discovery?.LocalAddresses;
                GUILayout.Label(addresses != null && addresses.Count > 0
                    ? L("Room IPv4  ", "IPv4 của phòng  ") + string.Join("   /   ", addresses)
                    : L("Room open. Check this device's IPv4 in network settings.",
                        "Phòng đã mở. Xem IPv4 của máy này trong cài đặt mạng."));
            }
            GUILayout.Label(status, GUILayout.MinHeight(32));
            bool back = GUILayout.Button(busy ? L("Cancel", "Hủy") : L("Back", "Quay lại"), GUILayout.Height(40));
            GUILayout.EndArea();
            if (back)
            {
                bool cancel = busy;
                Close();
                if (cancel) OpenLobby();
                else Open = false;
            }
            else if (create) BeginHost();
            else if (join != null) { retries = 0; Join(join); }
        }

        IPAddress DrawJoin()
        {
            GUILayout.Space(12);
            GUILayout.Label(L("Rooms on this network", "Phòng trong mạng này"));
            IPAddress selected = null;
            bool anyRoom = false;
            roomScroll = GUILayout.BeginScrollView(roomScroll, GUILayout.Height(108));
            if (discovery != null)
            {
                foreach (var ip in discovery.Rooms)
                {
                    anyRoom = true;
                    if (GUILayout.Button(L("Join ", "Vào phòng ") + ip, GUILayout.Height(42))) selected = ip;
                }
            }
            if (!anyRoom)
                GUILayout.Label(L("Searching… You can also enter the host's IP below.",
                    "Đang tìm phòng… Bạn cũng có thể nhập IP của chủ phòng bên dưới."));
            GUILayout.EndScrollView();
            GUILayout.Label(L("Host IPv4 address", "Địa chỉ IPv4 của chủ phòng"));
            GUILayout.BeginHorizontal();
            if (GameplayInput.Mobile)
            {
                string label = string.IsNullOrEmpty(address) ? L("Enter IP", "Nhập IP") : address;
                if (GUILayout.Button(label, GUILayout.Height(42)) && addressKeyboard == null)
                    addressKeyboard = TouchScreenKeyboard.Open(address, TouchScreenKeyboardType.NumbersAndPunctuation,
                        autocorrection: false, multiline: false, secure: false, alert: false, textPlaceholder: "", characterLimit: 15);
            }
            else address = GUILayout.TextField(address, 15, GUILayout.Height(42));
            bool manual = GUILayout.Button(L("Join by IP", "Vào bằng IP"), GUILayout.Height(42), GUILayout.Width(155));
            GUILayout.EndHorizontal();
            if (manual)
            {
                if (IPAddress.TryParse(address.Trim(), out var ip) && ip.AddressFamily == AddressFamily.InterNetwork &&
                    !ip.Equals(IPAddress.Any) && !ip.Equals(IPAddress.Broadcast)) return ip;
                status = L("Enter the host's IPv4 address.", "Hãy nhập IPv4 của chủ phòng.");
            }
            return selected;
        }

        async void BeginHost()
        {
            int ticket = BeginSession(true);
            try {
                round.PrepareWorld();
                listener = new TcpListener(IPAddress.Any, Port);
                listener.Start(1);
                StartDiscovery(true);
                status = L("Waiting for a player…", "Đang chờ đồng đội…");
                var accepted=await listener.AcceptTcpClientAsync();
                if(ticket!=generation){accepted.Close();return;}
                socket=accepted;
                listener.Stop();listener=null;
                StopDiscovery();
                deadline = Time.realtimeSinceStartup + ConnectTimeout;
                Configure();
                var stream=socket.GetStream();
                var input=new byte[6];
                var header = new byte[6];
                float nextFrame = 0;
                await LanLiveStream.Read(stream, input);
                if (ticket != generation) return;
                byte version = input[0];
                if (version != Version && version != HdVersion && version != LegacyVersion) throw new IOException("Protocol mismatch");
                CreateSupport(version);
                connected = true;
                if (!roundStarted) round.Menu.Resume();
                roundStarted = true;
                Debug.Log($"LAN: player joined from {socket.Client.RemoteEndPoint}, protocol {version}");
                if (version == Version)
                {
                    var peer = live = new LanLiveStream(stream);
                    peer.SetInput(input);
                    await CompleteFirst(peer.ReceiveInputs(), peer.SendFrames(), ProduceFrames(peer, ticket));
                    return;
                }
                while(ticket==generation) {
                    if (input[0] != version) throw new IOException("Protocol mismatch");
                    ApplyInput(input);
                    float wait = nextFrame - Time.realtimeSinceStartup;
                    if (wait > 0) await Task.Delay(Mathf.CeilToInt(wait * 1000));
                    if (ticket != generation) return;
                    nextFrame = Time.realtimeSinceStartup + FrameInterval;
                    UpdateRoundState();
                    byte[] frame = await Capture(ticket, version == HdVersion ? 74 : 65);
                    if (ticket != generation) return;
                    Buffer.BlockCopy(BitConverter.GetBytes(frame.Length), 0, header, 0, 4);
                    header[4] = state;
                    header[5] = bossPercent;
                    await SendFrameAndReadInput(stream, header, frame, input);
                }
            } catch(Exception e) { Failed(ticket,e); }
        }

        async void Join(IPAddress ip, byte version = Version, bool reconnecting = false)
        {
            address = ip.ToString();
            yaw = pitch = 0;
            int ticket = BeginSession(false);
            bool connectedToHost = false;
            try {
                status = reconnecting ? L("Rejoining the room…", "Đang vào lại phòng…")
                    : L("Connecting…", "Đang kết nối…");
                deadline = Time.realtimeSinceStartup + ConnectTimeout;
                socket=new TcpClient();
                await socket.ConnectAsync(ip,Port);
                if(ticket!=generation)return;
                connectedToHost = true;
                Configure();
                status = L("Waiting for the game image…", "Đang chờ hình ảnh từ chủ phòng…");
                deadline = Time.realtimeSinceStartup + StreamTimeout;
                pixels = new Texture2D(2, 2, TextureFormat.RGB24, false);
                var stream=socket.GetStream();
                nextInput = 0;
                if (version == Version)
                {
                    live = new LanLiveStream(stream);
                    await live.ReceiveFrames(Width * Height * 3);
                    return;
                }
                var header = new byte[6];
                var packet = new byte[6];
                packet[0] = version;
                while(ticket==generation) {
                    WriteInput(packet, false);
                    byte[] data = await SendInputAndReadFrame(stream, packet, header);
                    if(ticket!=generation)return;
                    PresentFrame(header, data);
                }
            }
            catch (Exception e)
            {
                var cause = e.GetBaseException();
                if (ticket == generation && connectedToHost && !connected && version > LegacyVersion &&
                    (cause is EndOfStreamException || cause is SocketException))
                {
                    Close();
                    Join(ip, (byte)(version - 1), reconnecting);
                    return;
                }
                Failed(ticket, e);
            }
        }

        static async Task CompleteFirst(params Task[] running)
        {
            var completed = await Task.WhenAny(running);
            foreach (var task in running)
                if (task != completed)
                    _ = task.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            await completed;
        }

        async Task ProduceFrames(LanLiveStream peer, int ticket)
        {
            var captures = new Queue<Task<byte[]>>();
            float nextCapture = 0;
            try
            {
                while (ticket == generation)
                {
                    byte[] newest = null;
                    while (captures.Count > 0 && captures.Peek().IsCompleted) newest = await captures.Dequeue();
                    if (newest != null) PublishFrame(peer, newest);
                    float now = Time.realtimeSinceStartup;
                    int capacity = useAsyncReadback ? (GameplayInput.Mobile ? 2 : 3) : 1;
                    if (now >= nextCapture && captures.Count < capacity)
                    {
                        captures.Enqueue(Capture(ticket, 70));
                        // Advance the target clock without issuing a burst after a slow game frame.
                        nextCapture = Mathf.Max(nextCapture + FrameInterval, now + FrameInterval * .25f);
                    }
                    await Awaitable.NextFrameAsync();
                }
            }
            finally
            {
                foreach (var pending in captures)
                    _ = pending.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            }
        }

        void PublishFrame(LanLiveStream peer, byte[] jpeg)
        {
            UpdateRoundState();
            var header = new byte[LanLiveStream.HeaderSize];
            Buffer.BlockCopy(BitConverter.GetBytes(jpeg.Length), 0, header, 0, 4);
            header[4] = state;
            header[5] = bossPercent;
            header[6] = (byte)round.NightDirector.CurrentPhase;
            header[7] = (byte)Mathf.Clamp(Mathf.RoundToInt(round.player.health), 0, 100);
            header[8] = (byte)magazine;
            header[9] = (byte)Mathf.RoundToInt(stamina * 100);
            header[10] = reloadUntil > 0 ? (byte)Mathf.RoundToInt(100 * Mathf.Clamp01(1 - (reloadUntil - Time.time) / 1.2f)) : (byte)255;
            header[11] = lightOn ? (byte)1 : (byte)0;
            peer.Publish(new LanLiveStream.Frame(header, jpeg));
        }

        void ApplyInput(byte[] packet)
        {
            movement = Vector2.ClampMagnitude(new Vector2(packet[1] - 128, packet[2] - 128) / 127f, 1);
            if (packet[0] != Version)
                movement = Vector2.ClampMagnitude(new Vector2(packet[1] - 1, packet[2] - 1), 1);
            yaw = packet[3] * 360f / 255;
            pitch = packet[4] * 170f / 255 - 85;
            controls = packet[5];
            trigger = (controls & LanLiveStream.Fire) != 0;
            jumping |= (controls & LanLiveStream.Jump) != 0;
            reloadRequested |= (controls & LanLiveStream.Reload) != 0;
            flashlightRequested |= (controls & LanLiveStream.Light) != 0;
            lastInput = Time.unscaledTime;
            deadline = Time.realtimeSinceStartup + StreamTimeout;
        }

        void WriteInput(byte[] packet, bool modern)
        {
            Vector2 move = GuestControlsActive ? GameplayInput.Move : Vector2.zero;
            bool fire = GuestControlsActive && (GameplayInput.Fire || guestShotPending);
            guestShotPending = false;
            packet[1] = (byte)(modern ? 128 + Mathf.RoundToInt(move.x * 127) : 1 + Mathf.RoundToInt(move.x));
            packet[2] = (byte)(modern ? 128 + Mathf.RoundToInt(move.y * 127) : 1 + Mathf.RoundToInt(move.y));
            packet[3] = (byte)(Mathf.Repeat(yaw, 360) * 255 / 360);
            packet[4] = (byte)((pitch + 85) * 255 / 170);
            packet[5] = fire ? LanLiveStream.Fire : (byte)0;
            if (modern && GuestControlsActive)
            {
                if (GameplayInput.Held(KeyCode.LeftShift)) packet[5] |= LanLiveStream.Run;
                if (GameplayInput.Aim) packet[5] |= LanLiveStream.Aim;
                packet[5] |= queuedControls;
            }
            queuedControls = 0;
        }

        void PresentFrame(byte[] header, byte[] jpeg)
        {
            if (!pixels.LoadImage(jpeg)) throw new IOException("Invalid image");
            state = header[4];
            bossPercent = header[5];
            if (header.Length == LanLiveStream.HeaderSize)
            {
                missionPhase = header[6];
                baleHealth = header[7];
                magazine = header[8];
                staminaPercent = header[9];
                reloadPercent = header[10];
                lightOn = header[11] != 0;
            }
            deadline = Time.realtimeSinceStartup + StreamTimeout;
            if (connected) return;
            connected = true;
            connectedAt = Time.realtimeSinceStartup;
            round.ShowRemoteView(true);
            if (GameplayInput.Mobile)
            {
                previousSleepTimeout = Screen.sleepTimeout;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                restoreSleepTimeout = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            PlayerPrefs.SetString("Bloodwood.LanHost", address);
            PlayerPrefs.Save();
            Debug.Log($"LAN: first game frame from {address} ({pixels.width} × {pixels.height}, protocol {(live == null ? "legacy" : "3")})");
        }

        static async Task SendFrameAndReadInput(NetworkStream stream, byte[] header, byte[] frame, byte[] input)
        {
            await stream.WriteAsync(header, 0, header.Length).ConfigureAwait(false);
            await stream.WriteAsync(frame, 0, frame.Length).ConfigureAwait(false);
            await LanLiveStream.Read(stream, input).ConfigureAwait(false);
        }

        static async Task<byte[]> SendInputAndReadFrame(NetworkStream stream, byte[] input, byte[] header)
        {
            await stream.WriteAsync(input, 0, input.Length).ConfigureAwait(false);
            await LanLiveStream.Read(stream, header).ConfigureAwait(false);
            int length = BitConverter.ToInt32(header, 0);
            if (length <= 0 || length > Width * Height * 3) throw new IOException("Invalid frame");
            var data = new byte[length];
            await LanLiveStream.Read(stream, data).ConfigureAwait(false);
            return data;
        }

        void Configure()
        {
            socket.NoDelay = true;
            socket.SendBufferSize = 48 * 1024;
            socket.ReceiveBufferSize = 96 * 1024;
        }

        int BeginSession(bool hosting)
        {
            StopDiscovery();
            oldBackground = Application.runInBackground;
            Application.runInBackground = true;
            host = hosting;
            busy = true;
            return ++generation;
        }

        void StartDiscovery(bool hosting)
        {
            StopDiscovery();
            try { discovery = new LanRoomDiscovery(hosting); }
            catch (SocketException e) { Debug.LogWarning("LAN discovery unavailable: " + e.Message); }
        }

        void StopDiscovery()
        {
            discovery?.Dispose();
            discovery = null;
        }

        void CreateSupport(byte version)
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
            int width = version == HdVersion ? Width : LegacyWidth;
            int height = version == HdVersion ? Height : LegacyHeight;
            target = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            if (!target.Create()) throw new IOException("Unable to create support camera texture");
            eyes.allowHDR = false;
            eyes.allowMSAA = false;
            eyes.targetTexture = target;
            eyes.aspect = (float)width / height;
            useAsyncReadback = SystemInfo.supportsAsyncGPUReadback;
            fall = nextShot = 0;
            stamina = 1;
            magazine = LanLiveStream.MagazineSize;
            if (version == Version)
            {
                supportLamp = new GameObject("Support flashlight");
                supportLamp.transform.SetParent(eyes.transform, false);
                var lamp = supportLamp.AddComponent<Light>();
                lamp.type = LightType.Spot;
                lamp.range = 22;
                lamp.spotAngle = 58;
                lamp.intensity = 2;
                supportLamp.SetActive(false);
            }
        }

        async Task<byte[]> Capture(int ticket, int quality)
        {
            var frameTarget = target;
            int width = frameTarget.width, height = frameTarget.height;
            try {
                support.transform.rotation = Quaternion.Euler(0, yaw, 0);
                eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                body.SetActive(false);hostStandIn.SetActive(true);
                eyes.Render();
            } finally { body.SetActive(true); hostStandIn.SetActive(false); }

            byte[] rgba = null;
            if (useAsyncReadback)
            {
                pendingReadbacks.TryGetValue(frameTarget, out int outstanding);
                pendingReadbacks[frameTarget] = outstanding + 1;
                try
                {
                    var frame = await AsyncGPUReadback.RequestAsync(frameTarget, 0, TextureFormat.RGBA32);
                    if (ticket != generation) return null;
                    if (frame.hasError) useAsyncReadback = false;
                    else rgba = frame.GetData<byte>().ToArray();
                }
                finally
                {
                    int remaining = pendingReadbacks[frameTarget] - 1;
                    if (remaining > 0) pendingReadbacks[frameTarget] = remaining;
                    else
                    {
                        pendingReadbacks.Remove(frameTarget);
                        if (target != frameTarget) Destroy(frameTarget);
                    }
                }
            }
            if (rgba == null)
            {
                if (pixels == null) pixels = new Texture2D(width, height, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = frameTarget;
                    pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    rgba = pixels.GetRawTextureData();
                }
                finally { RenderTexture.active = previous; }
            }
            return await Task.Run(() => ImageConversion.EncodeArrayToJPG(rgba, GraphicsFormat.R8G8B8A8_UNorm,
                (uint)width, (uint)height, 0, quality)).ConfigureAwait(false);
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            try { discovery?.Tick(now); }
            catch (SocketException e)
            {
                StopDiscovery();
                Debug.LogWarning("LAN discovery stopped: " + e.Message);
            }
            if (live != null && !host && !appPaused)
            {
                try { UpdateLiveGuest(now); }
                catch (Exception e) { Failed(generation, e); return; }
            }
            if (live != null && host && live.TakeInput(liveInput)) ApplyInput(liveInput);
            if (!appPaused && deadline > 0 && now >= deadline)
            {
                Failed(generation, new TimeoutException());
                return;
            }
            if (addressKeyboard != null)
            {
                if (addressKeyboard.status == TouchScreenKeyboard.Status.Done) address = addressKeyboard.text;
                if (addressKeyboard.status != TouchScreenKeyboard.Status.Visible) addressKeyboard = null;
            }
            if(!connected)return;
            if(!host) {
                if (GameplayInput.Down(KeyCode.Escape))
                {
                    guestPaused = !guestPaused;
                    if (!GameplayInput.Mobile)
                    {
                        Cursor.lockState = guestPaused ? CursorLockMode.None : CursorLockMode.Locked;
                        Cursor.visible = guestPaused;
                    }
                    return;
                }
                if (!GuestControlsActive) return;
                if (GameplayInput.FireDown) guestShotPending = true;
                if (GameplayInput.Down(KeyCode.Space)) queuedControls |= LanLiveStream.Jump;
                if (GameplayInput.Down(KeyCode.R)) queuedControls |= LanLiveStream.Reload;
                if (GameplayInput.Down(KeyCode.F)) queuedControls |= LanLiveStream.Light;
                Vector2 look = GameplayInput.Look;
                float sensitivity = UsingLiveControls && GameplayInput.Aim ? 1.25f : 2.6f;
                yaw = Mathf.Repeat(yaw + look.x * sensitivity, 360);
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, -85, 85);
                return;
            }
            bool jump = jumping, reload = reloadRequested, light = flashlightRequested;
            jumping = reloadRequested = flashlightRequested = false;
            if(!round.SimulationRunning)return;
            // Follow the host across the underground scene transition.
            if(Mathf.Abs(support.transform.position.y-round.player.transform.position.y)>30){
                support.enabled=false;support.transform.position=round.player.transform.position+Vector3.right;support.enabled=true;fall=0;
            }
            bool fresh=Time.unscaledTime-lastInput<.6f;
            support.transform.rotation=Quaternion.Euler(0,yaw,0);
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
            bool aim = live != null && fresh && (controls & LanLiveStream.Aim) != 0;
            bool run = live != null && fresh && !aim && (controls & LanLiveStream.Run) != 0 &&
                stamina > .05f && movement.sqrMagnitude > .02f;
            stamina = Mathf.Clamp01(stamina + (run ? -.25f : .2f) * Time.deltaTime);
            if (live != null)
            {
                eyes.fieldOfView = Mathf.MoveTowards(eyes.fieldOfView, aim ? 49f : 70f, 100f * Time.deltaTime);
                if (light && fresh)
                {
                    lightOn = !lightOn;
                    supportLamp?.SetActive(lightOn);
                }
                if (reloadUntil > 0 && Time.time >= reloadUntil)
                {
                    magazine = LanLiveStream.MagazineSize;
                    reloadUntil = 0;
                }
                if (fresh && reloadUntil == 0 && magazine < LanLiveStream.MagazineSize && (reload || magazine == 0))
                    reloadUntil = Time.time + 1.2f;
            }
            fall = support.isGrounded ? (live != null && fresh && jump ? 5.6f : -2f) : Mathf.Max(-30, fall - 20 * Time.deltaTime);
            float speed = aim ? 2.5f : run ? 6.2f : 4.3f;
            Vector3 walk=fresh?support.transform.TransformDirection(new Vector3(movement.x,0,movement.y))*speed:Vector3.zero;
            support.Move((walk+Vector3.up*fall)*Time.deltaTime);
            if(!fresh || !trigger || Time.time<nextShot)return;
            if (live != null)
            {
                if (reloadUntil > 0 || magazine <= 0) return;
                magazine--;
            }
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

        void UpdateLiveGuest(float now)
        {
            var frame = live.TakeFrame();
            if (frame != null) PresentFrame(frame.Header, frame.Jpeg);
            if (inputWrite != null)
            {
                if (!inputWrite.IsCompleted) return;
                inputWrite.GetAwaiter().GetResult();
                inputWrite = null;
            }
            if (now < nextInput) return;
            liveInput[0] = Version;
            WriteInput(liveInput, true);
            inputWrite = live.SendInput(liveInput);
            nextInput = now + 1f / 30f;
        }

        void UpdateRoundState()
        {
            state=(byte)(round.Expedition!=null && round.Expedition.Rescued?2:round.finished || round.player.health<=0?3:round.SimulationRunning?0:1);
            var director=round.NightDirector;
            bossPercent=director.SpiderBoss!=null?(byte)Mathf.RoundToInt(100*director.SpiderBoss.HealthFraction):
                director.Boss!=null?(byte)Mathf.RoundToInt(100*director.Boss.HealthFraction):(byte)255;
        }

        void OnGUI()
        {
            if(!connected || host)return;
            GUI.depth=-1000;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            GUI.DrawTexture(screen, Texture2D.blackTexture);
            GUI.DrawTexture(screen, pixels, GameplayInput.Mobile ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit);
            var label = state == 1 ? L("HOST PAUSED", "CHỦ PHÒNG TẠM DỪNG") :
                state == 2 ? L("EMMA RESCUED", "ĐÃ CỨU EMMA") :
                state == 3 ? L("RUN ENDED", "ĐÃ KẾT THÚC") : L("LAN CO-OP", "ĐỒNG ĐỘI LAN");
            LanSupportHud.Draw(label, live != null, missionPhase, baleHealth, staminaPercent, magazine,
                reloadPercent, bossPercent, guestPaused);
            if (guestPaused)
            {
                var panel = new Rect(Screen.width / 2f - 140, Screen.height / 2f - 60, 280, 120);
                BloodwoodUI.Frame(panel);
                if (GUI.Button(new Rect(panel.x + 12, panel.y + 12, panel.width - 24, 42), L("Continue", "Tiếp tục")))
                {
                    guestPaused = false;
                    if (!GameplayInput.Mobile) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                }
                if (GUI.Button(new Rect(panel.x + 12, panel.y + 66, panel.width - 24, 42), L("Leave room", "Rời phòng")))
                {
                    Close();
                    OpenLobby();
                }
            }
            else if (GameplayInput.Mobile) GameplayInput.Draw(null, UsingLiveControls, lightOn);
        }
        void Failed(int ticket,Exception e)
        {
            if (ticket != generation) return;
            Exception cause = e.GetBaseException();
            Debug.LogWarning("LAN: " + cause.GetType().Name + ": " + cause.Message);
            bool retryHost = host && socket != null && !round.finished && round.player != null && round.player.health > 0 &&
                (!connected || cause is SocketException || cause is EndOfStreamException || cause is TimeoutException);
            bool retryGuest = !host && (connected || retries > 0) &&
                (cause is SocketException || cause is EndOfStreamException || cause is TimeoutException) &&
                IPAddress.TryParse(address, out _);
            if (connected && !host && Time.realtimeSinceStartup - connectedAt > 10f) retries = 0;
            if (host && socket == null)
                status = L("Could not open the room on TCP 27817.", "Không mở được phòng trên cổng TCP 27817.");
            else if (connected)
                status = L("Connection lost. You can rejoin the room.", "Mất kết nối. Bạn có thể vào lại phòng.");
            else
                status = L("Could not join. Check the host's IP, Wi-Fi and game version.",
                    "Không vào được phòng. Hãy kiểm tra IP, Wi-Fi và phiên bản của chủ phòng.");
            Close();
            if (retryHost) BeginHost();
            else if (retryGuest && retries < 3 && IPAddress.TryParse(address, out var ip))
            {
                retries++;
                Rejoin(ip, generation);
            }
            else if (Open && !roundStarted) StartDiscovery(false);
        }

        async void Rejoin(IPAddress ip, int ticket)
        {
            status = L("Rejoining the room…", "Đang vào lại phòng…");
            await Task.Delay(750);
            if (ticket == generation && Open && !busy) Join(ip, Version, true);
        }

        void OnApplicationPause(bool paused)
        {
            appPaused = paused;
            if (!busy) return;
            if (!paused && deadline > 0) deadline = Time.realtimeSinceStartup + StreamTimeout;
            if (paused && !host)
            {
                GameplayInput.Sample(false, null);
                guestShotPending = false;
                queuedControls = 0;
            }
        }

        void Close()
        {
            StopDiscovery();
            if (addressKeyboard != null) { addressKeyboard.active = false; addressKeyboard = null; }
            guestShotPending = false;
            guestPaused = false;
            jumping = reloadRequested = flashlightRequested = lightOn = false;
            queuedControls = controls = 0;
            reloadUntil = 0;
            movement = Vector2.zero;
            trigger = false;
            deadline = 0;
            generation++;
            live?.Stop();
            live = null;
            if (inputWrite != null)
                _ = inputWrite.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            inputWrite = null;
            socket?.Close();socket=null;listener?.Stop();listener=null;
            if(support!=null){support.gameObject.SetActive(false);Destroy(support.gameObject);}
            if(hostStandIn!=null){hostStandIn.SetActive(false);Destroy(hostStandIn);}
            if(target!=null && !pendingReadbacks.ContainsKey(target)) Destroy(target);
            if(pixels!=null)Destroy(pixels);
            support = null; body = null; hostStandIn = null; eyes = null; pixels = null; target = null;
            supportLamp = null;
            if(!host && connected)
            {
                round.ShowRemoteView(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            if (restoreSleepTimeout)
            {
                Screen.sleepTimeout = previousSleepTimeout;
                restoreSleepTimeout = false;
            }
            if (busy) Application.runInBackground = oldBackground;
            connected=false;busy=false;
        }
        void OnDestroy(){Close();}
    }
}
