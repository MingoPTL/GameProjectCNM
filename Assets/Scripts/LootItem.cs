using UnityEngine;
using System.Collections.Generic;

namespace ForestSurvival
{
    public class LootItem : MonoBehaviour
    {
        public enum Kind { Gun, Ammo, Food, Flashlight, Battery, Rifle, Knife }
        public Kind kind;
        // Zero selects the default world pickup amount; dropped stacks carry an exact amount.
        public int amount;
        public bool grantsStarterAmmo = true;
        public int Amount => amount > 0 ? amount : kind == Kind.Ammo ? 24 : 1;
        public static readonly List<LootItem> Items = new List<LootItem>();
        bool collected;
        public bool UsesSalvageModel { get; private set; }
        public Vector3 InteractionPoint => UsesSalvageModel
            ? transform.position + transform.up * (kind == Kind.Ammo ? .15f : .08f)
            : transform.position;
        public string ItemName => new[] { "BERETTA", "AMMO BOX", "MED INJECTOR", "FLASHLIGHT", "BATTERY", "AKM", "BUTTERFLY KNIFE" }[(int)kind];
        void OnEnable() { Items.Add(this); }
        void OnDisable() { Items.Remove(this); }

        internal static string SalvageKey(Kind kind)
        {
            if (kind == Kind.Ammo) return "Ammo";
            if (kind == Kind.Food) return "Injector";
            if (kind == Kind.Flashlight) return "Flashlight";
            if (kind == Kind.Battery) return "Battery";
            return null;
        }

        public void BuildVisual(Material material)
        {
            string key = SalvageKey(kind);
            if (key != null)
            {
                if (kind == Kind.Battery && Amount == 1) key = "BatterySingle";
                GameObject pickup = Resources.Load<GameObject>("Salvage/" + key + "Pickup");
                if (pickup != null)
                {
                    Instantiate(pickup, transform, false);
                    UsesSalvageModel = true;
                    return;
                }
            }
            if (kind == Kind.Gun || kind == Kind.Rifle || kind == Kind.Food || kind == Kind.Knife)
            {
                BurnerModel.Create(kind == Kind.Gun ? "Beretta" : kind == Kind.Rifle ? "AKM" : kind == Kind.Knife ? "ButterflyKnife" : "Syringe", transform, true);
                return;
            }
            if (kind == Kind.Flashlight)
            {
                GameObject prefab = Resources.Load<GameObject>("Equipment/Flashlight");
                if (prefab != null)
                {
                    var visual = Instantiate(prefab, transform, false);
                    visual.transform.localScale = Vector3.one * (kind == Kind.Rifle ? 1 : 2);
                    foreach (Transform child in visual.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
                    return;
                }
            }
            Color dark = new Color(.12f, .15f, .18f);
            switch (kind)
            {
                case Kind.Gun:
                    Part(PrimitiveType.Cube, new Vector3(0, .12f, 0), new Vector3(.8f, .19f, .17f), dark, material);
                    Part(PrimitiveType.Cube, new Vector3(-.23f, -.1f, 0), new Vector3(.19f, .4f, .16f), new Color(.45f, .25f, .1f), material);
                    Part(PrimitiveType.Cube, new Vector3(.18f, .23f, 0), new Vector3(.09f, .05f, .08f), Color.gray, material);
                    break;
                case Kind.Ammo:
                    Part(PrimitiveType.Cube, Vector3.zero, new Vector3(.55f, .3f, .3f), new Color(.3f, .4f, .15f), material);
                    for (int i = 0; i < 3; i++)
                        Part(PrimitiveType.Capsule, new Vector3((i - 1) * .14f, .23f, 0), new Vector3(.09f, .16f, .09f), new Color(1, .7f, .15f), material);
                    break;
                case Kind.Food:
                    Part(PrimitiveType.Cube, Vector3.zero, new Vector3(.5f, .55f, .22f), new Color(.25f, .65f, .3f), material);
                    Part(PrimitiveType.Cube, new Vector3(0, .3f, 0), new Vector3(.53f, .06f, .25f), dark, material);
                    Part(PrimitiveType.Cube, new Vector3(0, 0, -.12f), new Vector3(.32f, .12f, .02f), Color.white, material);
                    Part(PrimitiveType.Cube, new Vector3(0, 0, -.13f), new Vector3(.12f, .32f, .02f), Color.white, material);
                    break;
                case Kind.Flashlight:
                    Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.18f, .25f, .18f), dark, material);
                    Part(PrimitiveType.Cylinder, new Vector3(0, .25f, 0), new Vector3(.32f, .1f, .32f), Color.gray, material);
                    Part(PrimitiveType.Cylinder, new Vector3(0, .36f, 0), new Vector3(.27f, .015f, .27f), Color.cyan, material);
                    break;
                case Kind.Battery:
                    Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(.25f, .25f, .25f), new Color(.85f, .55f, .1f), material);
                    Part(PrimitiveType.Cylinder, new Vector3(0, .18f, 0), new Vector3(.26f, .08f, .26f), dark, material);
                    Part(PrimitiveType.Cylinder, new Vector3(0, .29f, 0), new Vector3(.1f, .03f, .1f), Color.gray, material);
                    break;
            }
        }

        internal void RestOnSurface(Vector3 point, Vector3 normal)
        {
            if (!UsesSalvageModel) return;
            float yaw = 14f * Mathf.Sin(point.x * 3.7f + point.z * 2.1f);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, yaw, 0);
            transform.SetPositionAndRotation(point + normal * .004f, rotation);
        }

        void Part(PrimitiveType type, Vector3 position, Vector3 size, Color color, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position; part.transform.localScale = size;
            Collider collider = part.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>(); renderer.sharedMaterial = material;
            var properties = new MaterialPropertyBlock(); properties.SetColor("_Color", color); renderer.SetPropertyBlock(properties);
        }

        public bool VisibleTo(Survivor player)
        {
            Vector3 target = InteractionPoint;
            Vector3 point = player.view.WorldToViewportPoint(target);
            if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1) return false;
            return !Physics.Linecast(player.view.transform.position, target, ~(1 << 2), QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(player.transform.position + Vector3.up, target, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }
        public string Label => "Pick up " + ItemName + (kind == Kind.Gun || kind == Kind.Rifle || kind == Kind.Knife || kind == Kind.Flashlight ? "" : " ×" + Amount);
        public void Collect(Survivor player)
        {
            if (collected) return;
            if (player.Healing && (kind == Kind.Gun || kind == Kind.Rifle || kind == Kind.Knife))
            { player.Notify("Finish the injection before changing weapons."); return; }
            switch (kind)
            {
                case Kind.Knife:
                    if (player.hasKnife) { player.Notify("You already have a knife."); return; }
                    player.hasKnife = true; player.SelectKnife(); break;
                case Kind.Gun:
                case Kind.Rifle:
                    bool rifle = kind == Kind.Rifle;
                    if (rifle ? player.hasRifle : player.hasGun) { player.Notify("You already have this weapon."); return; }
                    if (rifle) player.hasRifle = true; else player.hasGun = true;
                    player.SelectWeapon(rifle, animateDraw: true);
                    player.EquipGun(true);
                    if (grantsStarterAmmo)
                    {
                        // Each new weapon starts with a full, independent magazine and 12 reserve rounds.
                        player.LoadMagazine(player.MagazineCapacity);
                        player.Inventory.TryAdd(SupplyKind.Ammo, 12);
                    }
                    else
                    {
                        int toLoad = Mathf.Min(player.MagazineCapacity - player.Magazine, player.ammo);
                        if (toLoad > 0 && player.Inventory.Consume(SupplyKind.Ammo, toLoad)) player.LoadMagazine(toLoad);
                    }
                    break;
                case Kind.Flashlight:
                    if (player.hasLight)
                    {
                        if (player.battery < 100f)
                        {
                            player.battery = 100f;
                            player.Notify("New flashlight: 100% battery!");
                            break;
                        }
                        if (player.Inventory.TryAdd(SupplyKind.Battery, 1))
                        {
                            player.Notify("Recovered one spare battery.");
                            break;
                        }
                        player.Notify("Flashlight owned and battery storage full.");
                        return;
                    }
                    player.hasLight = true; break;
                default:
                    SupplyKind supply = kind == Kind.Ammo ? SupplyKind.Ammo : kind == Kind.Food ? SupplyKind.Food : SupplyKind.Battery;
                    if (!player.Inventory.TryAdd(supply, Amount)) { player.Notify("Inventory full. Press Tab to sort or drop items."); return; }
                    if (kind == Kind.Ammo && player.HasSelectedWeapon && player.Magazine < player.MagazineCapacity)
                    {
                        int toLoad = Mathf.Min(player.MagazineCapacity - player.Magazine, player.ammo);
                        if (toLoad > 0 && player.Inventory.Consume(SupplyKind.Ammo, toLoad)) player.LoadMagazine(toLoad);
                    }
                    break;
            }
            collected = true; Items.Remove(this);
            var sounds = player.GetComponent<PlayerAudio>();
            if (sounds != null) sounds.Pickup();
            string msg = kind == Kind.Knife ? "KNIFE FOUND - [3] Equip/stow; LMB: slash"
                : (kind == Kind.Gun || kind == Kind.Rifle) ? "PICKED UP: " + player.WeaponName + " (" + player.Magazine + "/" + player.MagazineCapacity + " rounds) - LMB: fire | R: reload"
                : kind == Kind.Ammo ? "PICKED UP: AMMO x" + Amount + " (Magazine: " + player.Magazine + "/" + player.MagazineCapacity + " | Reserve: " + player.ammo + ") - LMB: fire"
                : kind == Kind.Flashlight ? "FLASHLIGHT FOUND - F: toggle"
                : kind == Kind.Food ? "PICKED UP: INJECTOR x" + Amount + " - [Q] heal"
                : "PICKED UP: BATTERY x" + Amount + " - B: replace cell";
            player.Notify(msg);
            Destroy(gameObject);
        }
    }
}
