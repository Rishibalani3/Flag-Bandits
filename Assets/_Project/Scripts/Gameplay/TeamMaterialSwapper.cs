using System.Collections.Generic;
using UnityEngine;

namespace FlagBandits.Gameplay
{
    /// <summary>
    /// Makes the map's team-coloured blocks follow TeamView: the viewer's own base looks blue and the enemy base red.
    /// Swaps shared material references instead of colours, so it also works on statically batched renderers.
    /// </summary>
    public class TeamMaterialSwapper : MonoBehaviour
    {
        // Must match the names created by RuinedTownBlockoutBuilder.CreateOrLoadMaterials.
        [SerializeField] private string blueMaterialName = "M_TeamBlue";
        [SerializeField] private string redMaterialName = "M_TeamRed";

        private struct TeamSlot
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public bool IsBlue;
        }

        private readonly List<TeamSlot> slots = new List<TeamSlot>();
        private readonly List<Material> materialBuffer = new List<Material>();
        private Material blueMaterial;
        private Material redMaterial;
        private bool collected;

        private void OnEnable()
        {
            TeamView.OnChanged += Apply;
            if (collected) Apply();
        }

        private void Start()
        {
            CollectSlots();
            Apply();
        }

        private void OnDisable()
        {
            TeamView.OnChanged -= Apply;
        }

        private void CollectSlots()
        {
            collected = true;
            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].GetSharedMaterials(materialBuffer);
                for (int m = 0; m < materialBuffer.Count; m++)
                {
                    Material mat = materialBuffer[m];
                    if (mat == null) continue;

                    bool isBlue = mat.name == blueMaterialName;
                    if (!isBlue && mat.name != redMaterialName) continue;

                    if (isBlue) blueMaterial = mat;
                    else redMaterial = mat;
                    slots.Add(new TeamSlot { Renderer = renderers[i], MaterialIndex = m, IsBlue = isBlue });
                }
            }
        }

        private void Apply()
        {
            // Both materials come from the scene, so a map with only one of them is left alone.
            if (blueMaterial == null || redMaterial == null) return;

            for (int i = 0; i < slots.Count; i++)
            {
                TeamSlot slot = slots[i];
                if (slot.Renderer == null) continue;

                Material wanted = slot.IsBlue != TeamView.IsSwapped ? blueMaterial : redMaterial;
                slot.Renderer.GetSharedMaterials(materialBuffer);
                if (slot.MaterialIndex >= materialBuffer.Count || materialBuffer[slot.MaterialIndex] == wanted) continue;

                materialBuffer[slot.MaterialIndex] = wanted;
                slot.Renderer.SetSharedMaterials(materialBuffer);
            }
        }
    }
}
