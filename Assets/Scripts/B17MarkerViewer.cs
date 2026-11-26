using System;
using System.Collections;
using AprilTag;
using UnityEngine;

namespace ForestSurvival
{
    [RequireComponent(typeof(Camera))]
    public sealed class B17MarkerViewer : MonoBehaviour
    {
        public const float PrintedTagWidth = .12f;
        public const float PoseTagWidth = PrintedTagWidth * 5f / 9f;
        const float ModelScale = .0045f;
        const int TagId = 0;

        Camera view;
        WebCamTexture feed;
        Texture2D upright;
        Material backdrop;
        Transform screen, exhibit;
        BiologicalLaboratory lab;
        TagDetector detector;
        Color32[] pixels, rotated;
        Font font;
        GUIStyle title, hint, action;
        string cameraMessage = "Đang mở camera sau…";
        float openedAt, lastSeen = float.NegativeInfinity;
        bool ready, canRetry, released;

        void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 30;
            view = GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.black;
            view.renderingPath = RenderingPath.Forward;
            view.allowHDR = false;
            view.allowMSAA = false;
            view.nearClipPlane = .015f;
            view.farClipPlane = 10f;
            font = Resources.Load<Font>("Menu/NotoSerif-Regular");

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Live camera feed";
            screen = quad.transform;
            screen.SetParent(view.transform, false);
            screen.localPosition = Vector3.forward * 5f;
            Destroy(quad.GetComponent<Collider>());
            backdrop = new Material(Shader.Find("Bloodwood/B17 Camera Feed"));
            quad.GetComponent<MeshRenderer>().sharedMaterial = backdrop;
            quad.SetActive(false);
        }

        IEnumerator Start()
        {
            yield return null;
            yield return OpenCamera();
        }

        IEnumerator OpenCamera()
        {
            canRetry = false;
            ready = false;
            if (feed != null)
            {
                feed.Stop();
                Destroy(feed);
                feed = null;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                cameraMessage = "Cho phép ứng dụng dùng camera để quét thẻ B-17.";
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                bool answered = false;
                callbacks.PermissionGranted += _ => answered = true;
                callbacks.PermissionDenied += _ => answered = true;
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, callbacks);
                float deadline = Time.realtimeSinceStartup + 30f;
                while (!answered && Time.realtimeSinceStartup < deadline) yield return null;
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
                {
                    Fail("Hãy bật quyền Camera cho Bloodwood B-17 Camera trong Cài đặt, rồi thử lại.");
                    yield break;
                }
            }
#endif

            foreach (var device in WebCamTexture.devices)
            {
                if (device.isFrontFacing) continue;
                feed = new WebCamTexture(device.name, 640, 480, 30);
                openedAt = Time.realtimeSinceStartup;
                cameraMessage = "Đang mở camera sau…";
                feed.Play();
                yield break;
            }
            Fail("Không tìm thấy camera sau. Kiểm tra quyền Camera rồi thử lại.");
        }

        void Update()
        {
            if (feed == null) return;
            if (!feed.didUpdateThisFrame || feed.width < 64 || feed.height < 64)
            {
                if (!ready && !canRetry && Time.realtimeSinceStartup - openedAt > 8f)
                    Fail("Camera chưa gửi hình. Đóng ứng dụng dùng camera khác và thử lại.");
                HideLostExhibit();
                return;
            }

            int angle = feed.videoRotationAngle;
            int rawWidth = feed.width, rawHeight = feed.height;
            int width = angle == 90 || angle == 270 ? rawHeight : rawWidth;
            int height = angle == 90 || angle == 270 ? rawWidth : rawHeight;
            if (upright == null || upright.width != width || upright.height != height)
                ConfigureFrame(width, height);

            pixels = feed.GetPixels32(pixels);
            Color32[] image = OrientFrame(rawWidth, rawHeight, angle, feed.videoVerticallyMirrored, width);
            upright.SetPixels32(image);
            upright.Apply(false);
            FitViewport();
            if (!ready)
            {
                ready = true;
                canRetry = false;
                screen.gameObject.SetActive(true);
                Debug.Log($"B17_CAMERA_READY {width}x{height} angle={angle}");
            }

            detector.ProcessImage(image, view.fieldOfView * Mathf.Deg2Rad, PoseTagWidth);
            foreach (var tag in detector.DetectedTags)
            {
                if (tag.ID != TagId || tag.Position.z <= view.nearClipPlane || tag.Position.z >= 4f) continue;
                PlaceExhibit(tag);
                return;
            }
            HideLostExhibit();
        }

        void ConfigureFrame(int width, int height)
        {
            detector?.Dispose();
            if (upright != null) Destroy(upright);
            detector = new TagDetector(width, height);
            upright = new Texture2D(width, height, TextureFormat.RGBA32, false);
            pixels = new Color32[width * height];
            rotated = new Color32[width * height];
            backdrop.mainTexture = upright;

            // Approximate the rear camera's long-side field of view. The background and pose solver share it.
            float halfSlope = Mathf.Tan(34f * Mathf.Deg2Rad) * height / Mathf.Max(width, height);
            view.fieldOfView = Mathf.Rad2Deg * 2f * Mathf.Atan(halfSlope);
            view.aspect = width / (float)height;
            float planeHeight = 10f * halfSlope;
            screen.localScale = new Vector3(planeHeight * view.aspect, planeHeight, 1f);
        }

        Color32[] OrientFrame(int width, int height, int angle, bool mirror, int outputWidth)
        {
            if (angle == 0 && !mirror) return pixels;
            for (int y = 0; y < height; y++)
            {
                int sourceRow = (mirror ? height - 1 - y : y) * width;
                for (int x = 0; x < width; x++)
                {
                    int destination = angle switch
                    {
                        90 => (width - 1 - x) * outputWidth + y,
                        180 => (height - 1 - y) * outputWidth + width - 1 - x,
                        270 => x * outputWidth + height - 1 - y,
                        _ => y * outputWidth + x
                    };
                    rotated[destination] = pixels[sourceRow + x];
                }
            }
            return rotated;
        }

        void FitViewport()
        {
            float display = Screen.width / (float)Screen.height;
            float width = Mathf.Min(1f, view.aspect / display);
            float height = Mathf.Min(1f, display / view.aspect);
            view.rect = new Rect((1f - width) * .5f, (1f - height) * .5f, width, height);
        }

        void PlaceExhibit(TagPose tag)
        {
            bool firstSeen = exhibit == null;
            if (firstSeen)
            {
                exhibit = new GameObject("B-17 AprilTag exhibit").transform;
                exhibit.SetParent(view.transform, false);
                lab = new GameObject("B-17 open-roof laboratory").AddComponent<BiologicalLaboratory>();
                lab.transform.SetParent(exhibit, false);
                lab.Build(tabletop: true);
                Quaternion flatOnMarker = Quaternion.Euler(-90f, 0f, 0f);
                lab.transform.SetLocalPositionAndRotation(flatOnMarker * (new Vector3(0f, .5f, -4f) * ModelScale), flatOnMarker);
                lab.transform.localScale = Vector3.one * ModelScale;
                Debug.Log("B17_MARKER_MODEL_READY tag=0");
            }

            float blend = !firstSeen && exhibit.gameObject.activeSelf ? .57f : 1f;
            exhibit.SetLocalPositionAndRotation(Vector3.Lerp(exhibit.localPosition, tag.Position, blend),
                Quaternion.Slerp(exhibit.localRotation, tag.Rotation, blend));
            exhibit.gameObject.SetActive(true);
            lastSeen = Time.realtimeSinceStartup;
        }

        void HideLostExhibit()
        {
            if (exhibit != null && Time.realtimeSinceStartup - lastSeen > .3f)
                exhibit.gameObject.SetActive(false);
        }

        void Fail(string message)
        {
            cameraMessage = message;
            canRetry = true;
            Debug.LogWarning("B17_CAMERA_WAIT: " + message);
        }

        void OnApplicationPause(bool paused)
        {
            if (feed == null) return;
            if (paused) feed.Stop();
            else
            {
                ready = false;
                openedAt = Time.realtimeSinceStartup;
                feed.Play();
            }
        }

        void OnDestroy()
        {
            detector?.Dispose();
            if (feed != null) { feed.Stop(); Destroy(feed); }
            if (upright != null) Destroy(upright);
            if (backdrop != null) Destroy(backdrop);
        }

        void OnGUI()
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { font = font, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                hint = new GUIStyle(GUI.skin.label) { font = font, wordWrap = true, alignment = TextAnchor.MiddleLeft };
                action = new GUIStyle(GUI.skin.button) { font = font, fontStyle = FontStyle.Bold };
                title.normal.textColor = new Color(.96f, .87f, .69f);
                hint.normal.textColor = Color.white;
            }

            Rect safe = Screen.safeArea;
            float scale = Mathf.Clamp(safe.height / 680f, .7f, 1.65f);
            float x = safe.xMin + 20 * scale, y = Screen.height - safe.yMax + 12 * scale;
            float width = Mathf.Min(safe.width - 40 * scale, 535 * scale);
            title.fontSize = Mathf.RoundToInt(23 * scale);
            hint.fontSize = Mathf.RoundToInt(16 * scale);
            action.fontSize = Mathf.RoundToInt(16 * scale);
            bool found = exhibit != null && exhibit.gameObject.activeSelf;
            string status = !ready ? cameraMessage : found
                ? (released ? "Buồng cách ly đã mở." : "Di chuyển điện thoại quanh thẻ để nhìn vào sa bàn.")
                : "Đưa ô vuông đen trắng trên thẻ B-17 vào khung hình.";

            Color previous = GUI.color;
            GUI.color = new Color(.05f, .065f, .063f, .89f);
            GUI.DrawTexture(new Rect(x, y, width, 88 * scale), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(x + 12 * scale, y, width - 24 * scale, 37 * scale), "B-17  /  PHÒNG THÍ NGHIỆM", title);
            GUI.Label(new Rect(x + 12 * scale, y + 35 * scale, width - 24 * scale, 46 * scale), status, hint);

            var rect = new Rect(x, Screen.height - safe.yMin - 64 * scale, 194 * scale, 48 * scale);
            if (canRetry && GUI.Button(rect, "Thử lại camera", action))
                StartCoroutine(OpenCamera());
            if (found && !released && GUI.Button(rect, "Mở buồng cách ly", action))
            {
                lab.ReleaseIsolation();
                released = true;
            }
        }
    }
}
