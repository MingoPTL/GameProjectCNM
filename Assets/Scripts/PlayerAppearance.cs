using UnityEngine;

namespace ForestSurvival
{
    // Rebind only the visual rig; inventory, weapon animations and player state stay on the survivor.
    public sealed class PlayerAppearance : MonoBehaviour
    {
        Survivor player;
        GameObject model;
        public string CurrentId { get; private set; } = CharacterSkins.DefaultId;
        public GameObject Model => model;
        public void Initialize(Survivor owner, GameObject initialModel)
        {
            player = owner; model = initialModel;
            Apply(CharacterSkins.Selected);
        }
        public bool Apply(CharacterSkins.Choice choice)
        {
            if (choice == null || player == null) return false;
            if (choice.Id == CurrentId) { player.Equipment.SetFirstPersonSkin(choice.Id); return true; }
            if (choice.Prefab == null) return false;
            GameObject next = Instantiate(choice.Prefab, transform, false);
            next.name = "Player model";
            foreach (Transform child in next.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
            foreach (Collider collider in next.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            player.Equipment.BindModel(next);
            player.Equipment.SetFirstPersonSkin(choice.Id);
            player.SetBody(next);
            if (model != null) { model.SetActive(false); Destroy(model); }
            model = next; CurrentId = choice.Id;
            return true;
        }
    }
}
