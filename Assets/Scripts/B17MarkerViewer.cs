using System;
using System.Collections;
using AprilTag;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestSurvival
{
    [RequireComponent(typeof(Camera))]
    public sealed class B17MarkerViewer : MonoBehaviour
    {
        public const string SceneName = "B17CameraAR";
        const string GameScene = "ForestPrototype";
        public const float PrintedTagWidth = .12f;
        public const float PoseTagWidth = PrintedTagWidth * 5f / 9f;
        const float ModelScale = .0045f;
        const float MinZoom = .5f;
        const float MaxZoom = 2.5f;
        const float MaxTilt = 60f;
        const int TagId = 0;
        static readonly Quaternion FlatOnMarker = Quaternion.Euler(-90f, 0f, 0f);

        // Lab-local positions of the three specimen tanks and the Isolation 04 suite.
        static readonly (Vector3 Position, string Name, string Description)[] Points =
        {
            (new Vector3(-5.8f, 2.2f, -11.5f), "01 / Boss Nai", "Mẫu sọ và gạc của sinh vật được giữ trong bể nuôi cấy."),
            (new Vector3(-5.8f, 2.1f, -7.5f), "02 / Boss Nhện", "Mẫu chân trước của Boss Nhện được lưu trong bể cách ly."),
            (new Vector3(-5.8f, 2.1f, 8f), "03 / Sói", "Mẫu đầu sói được giữ để nghiên cứu tại B-17."),
            (new Vector3(0f, 2.2f, 28f), "04 / Buồng Emma", "Emma ở trong buồng cách ly. Dùng nút bên dưới để mở hoặc đóng cửa.")
        };

        Camera view;
        WebCamTexture feed;
        Texture2D upright;
        Material backdrop;
        Transform screen, exhibit;
        BiologicalLaboratory lab;
        B17TabletopPatrols patrols;
        TagDetector detector;
        Color32[] pixels, rotated;
        Font font;
        GUIStyle title, hint, action, marker;
        string cameraMessage = "Đang mở camera sau…";
        float openedAt, lastSeen = float.NegativeInfinity;
        float modelZoom = 1f, modelYaw, modelPitch;
        int gestureFinger = -1, selectedPoint = -1;
        Vector2 gestureStart;
        bool ready, canRetry, rotating;
        int previousFrameRate;

        void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            previousFrameRate = Application.targetFrameRate;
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
                    Fail("Hãy bật quyền Camera cho Bloodwood trong Cài đặt, rồi thử lại.");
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
            if (Input.GetKeyDown(KeyCode.Escape) && ReturnToGame()) return;
            if (feed == null) return;
            UpdateGestures();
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
                ApplyModelRotation();
                lab.transform.localScale = Vector3.one * ModelScale;
                var patrolRoot = new GameObject("B-17 tabletop patrols");
                patrolRoot.transform.SetParent(lab.transform, false);
                patrols = patrolRoot.AddComponent<B17TabletopPatrols>();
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

        void UpdateGestures()
        {
            int touchCount = Input.touchCount;
            if (!ready || exhibit == null || !exhibit.gameObject.activeSelf || touchCount != 1)
            {
                gestureFinger = -1;
                if (ready && exhibit != null && exhibit.gameObject.activeSelf && touchCount == 2)
                    UpdatePinchZoom();
                return;
            }

            Touch touch = Input.GetTouch(0);
            Vector2 screenPoint = new Vector2(touch.position.x, Screen.height - touch.position.y);
            GetLayout(out float scale, out Rect panel, out Rect toolbar);
            bool overUi = panel.Contains(screenPoint) || toolbar.Contains(screenPoint) || BackRect(scale, panel).Contains(screenPoint);
            if (touch.phase == TouchPhase.Began)
            {
                gestureFinger = !overUi && view.pixelRect.Contains(touch.position) ? touch.fingerId : -1;
                gestureStart = touch.position;
                rotating = false;
                return;
            }
            if (gestureFinger != touch.fingerId) return;

            float dragThreshold = 12f * scale;
            bool moved = (touch.position - gestureStart).sqrMagnitude >= dragThreshold * dragThreshold;
            if (touch.phase == TouchPhase.Moved && (rotating || moved))
            {
                rotating = true;
                modelYaw = Mathf.Repeat(modelYaw + touch.deltaPosition.x * 270f / view.pixelWidth, 360f);
                modelPitch = Mathf.Clamp(modelPitch + touch.deltaPosition.y * 165f / view.pixelHeight, -MaxTilt, MaxTilt);
                ApplyModelRotation();
            }
            if (touch.phase == TouchPhase.Ended && !rotating && !moved && !overUi)
                SelectPoint(screenPoint, scale, panel, toolbar);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) gestureFinger = -1;
        }

        void ApplyModelRotation()
        {
            Quaternion rotation = FlatOnMarker * Quaternion.AngleAxis(modelPitch, Vector3.right) *
                Quaternion.AngleAxis(modelYaw, Vector3.up);
            lab.transform.SetLocalPositionAndRotation(rotation * (new Vector3(0f, .5f, -4f) * ModelScale), rotation);
        }

        bool TryGetPointRect(int index, float scale, Rect panel, Rect toolbar, out Rect rect)
        {
            Vector3 projected = view.WorldToScreenPoint(lab.transform.TransformPoint(Points[index].Position));
            float size = 32f * scale;
            rect = new Rect(projected.x - size * .5f, Screen.height - projected.y - size * .5f, size, size);
            return projected.z > view.nearClipPlane && view.pixelRect.Contains(new Vector2(projected.x, projected.y)) &&
                !rect.Overlaps(panel) && !rect.Overlaps(toolbar);
        }

        void SelectPoint(Vector2 touch, float scale, Rect panel, Rect toolbar)
        {
            int nearest = -1;
            float best = 28f * scale;
            for (int i = 0; i < Points.Length; i++)
            {
                if (!TryGetPointRect(i, scale, panel, toolbar, out var rect)) continue;
                float distance = Vector2.Distance(touch, rect.center);
                if (distance >= best) continue;
                nearest = i;
                best = distance;
            }
            selectedPoint = nearest == selectedPoint ? -1 : nearest;
        }

        void UpdatePinchZoom()
        {
            Touch first = Input.GetTouch(0);
            Touch second = Input.GetTouch(1);
            if (!IsPinchTouch(first.phase) || !IsPinchTouch(second.phase)) return;

            Vector2 separation = first.position - second.position;
            float previousDistance = (separation - first.deltaPosition + second.deltaPosition).magnitude;
            float distance = separation.magnitude;
            if (previousDistance >= 8f && distance >= 8f)
                SetZoom(modelZoom * (distance / previousDistance));
        }

        static bool IsPinchTouch(TouchPhase phase)
        {
            return phase == TouchPhase.Moved || phase == TouchPhase.Stationary;
        }

        void SetZoom(float value)
        {
            modelZoom = Mathf.Clamp(value, MinZoom, MaxZoom);
            exhibit.localScale = Vector3.one * modelZoom;
        }

        void Fail(string message)
        {
            cameraMessage = message;
            canRetry = true;
            Debug.LogWarning("B17_CAMERA_WAIT: " + message);
        }

        void OnApplicationPause(bool paused)
        {
            gestureFinger = -1;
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
            Application.targetFrameRate = previousFrameRate;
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
                marker = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                title.normal.textColor = new Color(.96f, .87f, .69f);
                hint.normal.textColor = Color.white;
            }

            GetLayout(out float scale, out Rect panel, out Rect toolbar);
            title.fontSize = Mathf.RoundToInt(23 * scale);
            hint.fontSize = Mathf.RoundToInt(16 * scale);
            action.fontSize = Mathf.RoundToInt(16 * scale);
            bool found = exhibit != null && exhibit.gameObject.activeSelf;
            bool inspecting = ready && found && selectedPoint >= 0;
            string status = !ready ? cameraMessage : found
                ? (inspecting ? Points[selectedPoint].Description : "Kéo ngang để xoay, kéo dọc để nghiêng. Chụm hai ngón để zoom, chạm + để khám phá.")
                : "Đưa ô vuông đen trắng trên thẻ B-17 vào khung hình.";
            string heading = inspecting ? Points[selectedPoint].Name : "B-17  /  PHÒNG THÍ NGHIỆM";

            Color previous = GUI.color;
            GUI.color = new Color(.05f, .065f, .063f, .89f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(panel.x + 12 * scale, panel.y, panel.width - 24 * scale, 37 * scale), heading, title);
            GUI.Label(new Rect(panel.x + 12 * scale, panel.y + 35 * scale, panel.width - 24 * scale, 46 * scale), status, hint);

            if (Application.CanStreamedLevelBeLoaded(GameScene) &&
                GUI.Button(BackRect(scale, panel), GameLanguage.Choose("Back to menu", "Về menu"), action))
            {
                ReturnToGame();
                return;
            }

            Rect door = ControlRect(toolbar, 0, scale);
            if (canRetry && GUI.Button(door, "Thử lại camera", action))
                StartCoroutine(OpenCamera());
            if (!ready || !found) return;
            DrawPoints(scale, panel, toolbar);
            bool buttonsEnabled = GUI.enabled;
            bool canTap = buttonsEnabled && Input.touchCount < 2;
            GUI.enabled = canTap;
            if (GUI.Button(door, lab.IsolationOpen ? "Đóng buồng cách ly" : "Mở buồng cách ly", action))
                lab.SetIsolationOpen(!lab.IsolationOpen);
            GUI.enabled = canTap && !Mathf.Approximately(modelZoom, 1f);
            string zoomLabel = Mathf.Approximately(modelZoom, 1f) ? "100%" : $"Về 100% ({Mathf.RoundToInt(modelZoom * 100f)}%)";
            if (GUI.Button(ControlRect(toolbar, 1, scale), zoomLabel, action)) SetZoom(1f);
            GUI.enabled = canTap && (!Mathf.Approximately(Mathf.DeltaAngle(0f, modelYaw), 0f) || !Mathf.Approximately(modelPitch, 0f));
            if (GUI.Button(ControlRect(toolbar, 2, scale), "Về góc gốc", action))
            {
                modelYaw = modelPitch = 0f;
                ApplyModelRotation();
            }
            GUI.enabled = canTap;
            bool patrolsVisible = patrols.gameObject.activeSelf;
            if (GUI.Button(ControlRect(toolbar, 3, scale), patrolsVisible ? "Ẩn quái" : "Hiện quái", action))
                patrols.gameObject.SetActive(!patrolsVisible);
            GUI.enabled = buttonsEnabled;
        }

        void DrawPoints(float scale, Rect panel, Rect toolbar)
        {
            marker.fontSize = Mathf.RoundToInt(22 * scale);
            for (int i = 0; i < Points.Length; i++)
            {
                if (!TryGetPointRect(i, scale, panel, toolbar, out var rect)) continue;
                marker.normal.textColor = i == selectedPoint ? new Color(1f, .82f, .43f) : new Color(.55f, 1f, .88f);
                GUI.Box(rect, GUIContent.none);
                GUI.Label(rect, "+", marker);
            }
        }

        static void GetLayout(out float scale, out Rect panel, out Rect toolbar)
        {
            Rect safe = Screen.safeArea;
            scale = Mathf.Clamp(safe.height / 680f, .7f, 1.65f);
            float x = safe.xMin + 20 * scale, y = Screen.height - safe.yMax + 12 * scale;
            float width = Mathf.Min(safe.width - 40 * scale, 535 * scale);
            panel = new Rect(x, y, width, 88 * scale);
            toolbar = new Rect(x, Screen.height - safe.yMin - 64 * scale,
                Mathf.Min(safe.width - 40 * scale, 760 * scale), 48 * scale);
        }

        static Rect ControlRect(Rect toolbar, int index, float scale)
        {
            float gap = 8f * scale;
            float width = (toolbar.width - gap * 3f) / 4f;
            return new Rect(toolbar.x + index * (width + gap), toolbar.y, width, toolbar.height);
        }

        static Rect BackRect(float scale, Rect panel)
        {
            return new Rect(Screen.safeArea.xMax - 151 * scale, panel.y, 131 * scale, 42 * scale);
        }

        static bool ReturnToGame()
        {
            if (!Application.CanStreamedLevelBeLoaded(GameScene)) return false;
            SceneManager.LoadScene(GameScene);
            return true;
        }
    }
}
