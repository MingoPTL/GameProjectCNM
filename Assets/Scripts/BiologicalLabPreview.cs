using UnityEngine;

namespace ForestSurvival
{
    public sealed class BiologicalLabPreview : MonoBehaviour
    {
        Camera view;float yaw,pitch;
        void Start()
        {
            var lab=new GameObject("B-17 preview").AddComponent<BiologicalLaboratory>();lab.Build();
            view=new GameObject("Inspection camera").AddComponent<Camera>();view.tag="MainCamera";view.gameObject.AddComponent<AudioListener>();
            view.transform.position=new Vector3(0,1.8f,-9);view.fieldOfView=65;view.nearClipPlane=.05f;view.allowHDR=true;
            view.renderingPath=RenderingPath.DeferredShading;
            view.gameObject.AddComponent<B17CameraLook>();
            RenderSettings.fog=false;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.16f,.2f,.21f);
            view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.015f,.02f,.025f);
            Cursor.lockState=CursorLockMode.Locked;
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape))Cursor.lockState=CursorLockMode.None;
            if(Input.GetMouseButtonDown(0))Cursor.lockState=CursorLockMode.Locked;
            if(Cursor.lockState!=CursorLockMode.Locked)return;
            yaw+=Input.GetAxis("Mouse X")*2;pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-85,85);view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            Vector3 move=view.transform.forward*Input.GetAxis("Vertical")+view.transform.right*Input.GetAxis("Horizontal");
            if(Input.GetKey(KeyCode.E))move+=Vector3.up;if(Input.GetKey(KeyCode.Q))move-=Vector3.up;
            view.transform.position+=move*Time.deltaTime*(Input.GetKey(KeyCode.LeftShift)?7:3);
        }
        void OnGUI(){GUI.Label(new Rect(16,16,700,30),"B-17 INTERIOR PREVIEW  |  WASD + mouse  |  Q/E height  |  Shift fast  |  Esc release cursor");}
        void OnDestroy(){Cursor.lockState=CursorLockMode.None;}
    }
}
