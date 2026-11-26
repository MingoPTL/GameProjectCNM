using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ForestSurvival
{
    [RequireComponent(typeof(ARTrackedImageManager))]
    public sealed class B17ARViewer : MonoBehaviour
    {
        public const string SceneName = "B17AR";
        public const string ReferenceName = "B17 Field Dossier";
        const float ModelScale = .0065f;

        ARTrackedImageManager images;
        Transform exhibit;
        BiologicalLaboratory lab;
        Font font;
        GUIStyle heading, instructions, button;
        TrackableId currentImage;
        bool released;

        void Awake()
        {
            images = GetComponent<ARTrackedImageManager>();
            font = Resources.Load<Font>("Menu/NotoSerif-Regular");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            if (ARSession.state == ARSessionState.SessionTracking)
            {
                foreach (ARTrackedImage image in images.trackables)
                {
                    if (image.referenceImage.name != ReferenceName)
                        continue;
                    if (image.trackingState == TrackingState.Limited && exhibit != null &&
                        exhibit.gameObject.activeSelf && image.trackableId == currentImage)
                        return;
                    if (image.trackingState != TrackingState.Tracking) continue;

                    if (exhibit == null) CreateExhibit();
                    currentImage = image.trackableId;
                    exhibit.SetPositionAndRotation(image.transform.position, image.transform.rotation);
                    exhibit.gameObject.SetActive(true);
                    return;
                }
            }

            if (exhibit != null) exhibit.gameObject.SetActive(false);
        }

        void CreateExhibit()
        {
            exhibit = new GameObject("B-17 AR exhibit").transform;
            exhibit.SetParent(transform, false);
            lab = new GameObject("B-17 open-roof laboratory").AddComponent<BiologicalLaboratory>();
            lab.transform.SetParent(exhibit, false);
            lab.Build(tabletop: true);
            // The hall runs from z=-24 to z=32. Align its footprint with the centre of the card.
            lab.transform.localPosition = new Vector3(0f, .5f, -4f) * ModelScale;
            lab.transform.localScale = Vector3.one * ModelScale;
        }

        void OnGUI()
        {
            float scale = Mathf.Clamp(Screen.safeArea.width / 780f, .65f, 1.8f);
            if (heading == null)
            {
                heading = new GUIStyle(GUI.skin.label) { font = font, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                instructions = new GUIStyle(GUI.skin.label) { font = font, wordWrap = true, alignment = TextAnchor.MiddleLeft };
                button = new GUIStyle(GUI.skin.button) { font = font };
                heading.normal.textColor = new Color(.92f, .84f, .68f);
                instructions.normal.textColor = Color.white;
            }
            heading.fontSize = Mathf.RoundToInt(24 * scale);
            instructions.fontSize = Mathf.RoundToInt(17 * scale);
            button.fontSize = Mathf.RoundToInt(16 * scale);

            Rect safe = Screen.safeArea;
            float x = safe.x + 16 * scale;
            float y = Screen.height - safe.yMax + 12 * scale;
            float width = Mathf.Min(safe.width - 32 * scale, 560 * scale);
            DrawPanel(new Rect(x, y, width, 95 * scale));
            GUI.Label(new Rect(x + 13 * scale, y + 4 * scale, width - 26 * scale, 31 * scale), "B-17  /  PHÒNG THÍ NGHIỆM", heading);
            GUI.Label(new Rect(x + 13 * scale, y + 35 * scale, width - 26 * scale, 55 * scale), Status(), instructions);

            float buttonY = Screen.height - safe.yMin - 59 * scale;
            if (GUI.Button(new Rect(x, buttonY, 132 * scale, 45 * scale), "Menu game", button))
                SceneManager.LoadScene("ForestPrototype");
            if (exhibit != null && exhibit.gameObject.activeSelf && !released &&
                GUI.Button(new Rect(x + 143 * scale, buttonY, 162 * scale, 45 * scale), "Mở buồng cách ly", button))
            {
                lab.ReleaseIsolation();
                released = true;
            }
        }

        string Status()
        {
            switch (ARSession.state)
            {
                case ARSessionState.Unsupported: return "Điện thoại cần hỗ trợ ARCore và có quyền dùng camera.";
                case ARSessionState.NeedsInstall:
                case ARSessionState.Installing: return "Cài hoặc cập nhật Google Play Services for AR để mở camera.";
                case ARSessionState.SessionTracking:
                    if (exhibit != null && exhibit.gameObject.activeSelf)
                        return released ? "Buồng cách ly đã mở." : "Di chuyển điện thoại quanh sa bàn để xem bên trong.";
                    return "Đặt ảnh B-17 trên bàn, đưa cả ảnh vào giữa khung hình.";
                default: return "Đang mở camera AR. Cho phép dùng camera nếu được hỏi.";
            }
        }

        static void DrawPanel(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.055f, .065f, .063f, .88f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
