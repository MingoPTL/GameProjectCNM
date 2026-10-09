using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestSurvival
{
    public class SpawnCabin : MonoBehaviour
    {
        public CabinProgress Progress { get; } = new CabinProgress();
        readonly List<Material> materials = new List<Material>();
        Transform door;
        GameObject hiddenKey, fragment;
        Collider fragmentTrigger;
        public static bool InFootprint(float x, float z, float padding = 1f)
            => Mathf.Abs(x) < 4 + padding && z > 1.5f - padding && z < 8.5f + padding;

        Material Mat(Color color, bool glass = false)
        {
            Material m = new Material(Shader.Find("Standard")); m.color = color;
            m.SetFloat("_Glossiness", glass ? .75f : .12f);
            if (glass)
            {
                m.SetFloat("_Mode", 3); m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.renderQueue = 3000;
            }
            materials.Add(m); return m;
        }
        GameObject Box(Transform parent, string name, Vector3 p, Vector3 size, Material m, bool solid = true)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            obj.transform.SetParent(parent, false); obj.transform.localPosition = p; obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = m;
            if (!solid) { obj.GetComponent<Collider>().enabled = false; Destroy(obj.GetComponent<Collider>()); }
            return obj;
        }
        CabinInteractable Target(GameObject obj, CabinInteractable.Target type)
        {
            CabinInteractable target = obj.AddComponent<CabinInteractable>(); target.cabin = this; target.target = type; return target;
        }
        public void Build(float ground)
        {
            transform.localPosition = new Vector3(0, ground, 5);
            Material wood = Mat(new Color(.26f, .14f, .075f)), trim = Mat(new Color(.12f, .07f, .04f));
            Material floor = Mat(new Color(.39f, .27f, .16f)), roof = Mat(new Color(.11f, .16f, .15f));
            Material cloth = Mat(new Color(.28f, .39f, .33f)), pillow = Mat(new Color(.72f, .68f, .53f));
            Material glass = Mat(new Color(.37f, .68f, .72f, .18f), true), gold = Mat(new Color(1, .69f, .12f));
            Material fragmentMat = Mat(new Color(.3f, .9f, 1));
            fragmentMat.EnableKeyword("_EMISSION"); fragmentMat.SetColor("_EmissionColor", new Color(.08f, .3f, .35f));
            Box(transform, "Wood floor", new Vector3(0, .08f, 0), new Vector3(8.2f, .16f, 7.2f), floor);
            Box(transform, "Back wall", new Vector3(0, 1.65f, 3.5f), new Vector3(8, 3, .2f), wood);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(transform, "Side wall", new Vector3(side * 4, 1.65f, 0), new Vector3(.2f, 3, 7), wood);
                Box(transform, "Front sill", new Vector3(side * 2.5f, .6f, -3.5f), new Vector3(3, .9f, .2f), wood);
                Box(transform, "Front upper wall", new Vector3(side * 2.5f, 2.75f, -3.5f), new Vector3(3, .8f, .2f), wood);
                foreach (float edge in new[] { -1f, 1f })
                    Box(transform, "Window surround", new Vector3(side * 2.5f + edge * 1.15f, 1.7f, -3.5f), new Vector3(.7f, 1.3f, .2f), wood);
                Box(transform, "Window glass", new Vector3(side * 2.5f, 1.7f, -3.5f), new Vector3(1.6f, 1.3f, .05f), glass);
                Box(transform, "Window crossbar", new Vector3(side * 2.5f, 1.7f, -3.54f), new Vector3(.06f, 1.3f, .08f), trim);
                GameObject slope = Box(transform, "Sloping roof", new Vector3(side * 2.15f, 3.65f, 0), new Vector3(4.65f, .18f, 7.8f), roof);
                slope.transform.localRotation = Quaternion.Euler(0, 0, -side * 18);
            }
            Box(transform, "Door lintel", new Vector3(0, 2.85f, -3.5f), new Vector3(2, .6f, .2f), trim);
            // The doorway is open and wide enough for both the player and pursuing enemies.
            GameObject bed = new GameObject("Bed - search underneath"); bed.transform.SetParent(transform, false);
            bed.transform.localPosition = new Vector3(-2.35f, 0, 1.2f); Target(bed, CabinInteractable.Target.Bed);
            Box(bed.transform, "Bed frame", new Vector3(0, .72f, 0), new Vector3(1.85f, .15f, 2.6f), trim);
            Box(bed.transform, "Mattress", new Vector3(0, .91f, 0), new Vector3(1.75f, .25f, 2.5f), cloth);
            Box(bed.transform, "Pillow", new Vector3(0, 1.1f, .82f), new Vector3(1.2f, .15f, .5f), pillow);
            for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
                Box(bed.transform, "Bed leg", new Vector3(x * .78f, .42f, z * 1.1f), new Vector3(.12f, .55f, .12f), trim);
            hiddenKey = new GameObject("Cabinet key under bed"); hiddenKey.transform.SetParent(bed.transform, false);
            hiddenKey.transform.localPosition = new Vector3(.65f, .23f, -.3f);
            Box(hiddenKey.transform, "Key shaft", Vector3.zero, new Vector3(.3f, .035f, .045f), gold, false);
            Box(hiddenKey.transform, "Key bow", new Vector3(-.2f, 0, 0), new Vector3(.13f, .04f, .14f), gold, false);
            Box(hiddenKey.transform, "Key tooth", new Vector3(.1f, 0, .055f), new Vector3(.04f, .04f, .1f), gold, false);
            GameObject cabinet = new GameObject("Locked glass cabinet"); cabinet.transform.SetParent(transform, false);
            cabinet.transform.localPosition = new Vector3(2.55f, 0, 2.25f); Target(cabinet, CabinInteractable.Target.Cabinet);
            Box(cabinet.transform, "Back", new Vector3(0, 1.2f, .5f), new Vector3(1.8f, 2.1f, .12f), wood);
            foreach (float x in new[] { -.9f, .9f })
                Box(cabinet.transform, "Side", new Vector3(x, 1.2f, 0), new Vector3(.12f, 2.1f, 1), glass);
            foreach (float y in new[] { .3f, 1.1f, 2.2f })
                Box(cabinet.transform, "Shelf", new Vector3(0, y, 0), new Vector3(1.9f, .12f, 1.1f), wood);
            door = new GameObject("Glass door hinge").transform; door.SetParent(cabinet.transform, false); door.localPosition = new Vector3(-.9f, 0, -.56f);
            Box(door, "Glass door", new Vector3(.9f, 1.25f, 0), new Vector3(1.8f, 1.9f, .06f), glass);
            Box(door, "Door handle and lock", new Vector3(1.65f, 1.12f, -.08f), new Vector3(.08f, .3f, .1f), gold);
            fragment = new GameObject("Key fragment"); fragment.transform.SetParent(cabinet.transform, false); fragment.transform.localPosition = new Vector3(0, 1.35f, -.06f);
            Box(fragment.transform, "Fragment stem", Vector3.zero, new Vector3(.42f, .09f, .12f), fragmentMat, false);
            Box(fragment.transform, "Broken key tooth", new Vector3(.12f, -.08f, 0), new Vector3(.09f, .18f, .12f), fragmentMat, false);
            BoxCollider trigger = fragment.AddComponent<BoxCollider>(); trigger.size = new Vector3(.6f, .5f, .4f); trigger.isTrigger = true; trigger.enabled = false;
            fragmentTrigger = trigger; Target(fragment, CabinInteractable.Target.Fragment);
            Light light = new GameObject("Warm cabin lamp").AddComponent<Light>(); light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0, 2.6f, .5f); light.type = LightType.Point;
            light.color = new Color(1, .78f, .48f); light.intensity = 1.5f; light.range = 7; light.shadows = LightShadows.None;
        }

        public void Interact(CabinInteractable.Target target, Survivor player)
        {
            if (!player.CanAct || !ForestRound.Active.IsPlaying || player.InventoryOpen || Cursor.lockState != CursorLockMode.Locked) return;
            if (target == CabinInteractable.Target.Bed)
            {
                if (Progress.PickKey()) { hiddenKey.SetActive(false); player.Notify("Tim thay chia khoa mo tu kinh duoi giuong!"); }
                else player.Notify("Duoi giuong khong con gi.");
            }
            else if (target == CabinInteractable.Target.Cabinet)
            {
                if (Progress.Unlock())
                {
                    door.localRotation = Quaternion.Euler(0, 105, 0); fragmentTrigger.enabled = true;
                    Physics.SyncTransforms(); player.Notify("Da mo tu. Nhin vao manh chia va nhan E de lay.");
                }
                else player.Notify(Progress.Unlocked ? "Tu da mo. Hay lay manh chia ben trong." : "Tu bi khoa. Can tim chia khoa trong nha.");
            }
            else if (Progress.TakeFragment())
            {
                fragment.SetActive(false); ForestRound.Active.WinWithFragment();
            }
        }
        void OnDestroy() { foreach (Material material in materials) if (material != null) Destroy(material); }
    }
}
