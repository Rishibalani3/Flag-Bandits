using UnityEngine;

namespace FlagBandits.Combat
{
    /// <summary>
    /// Renders and animates the currently equipped blockout weapon mesh on a player
    /// (both local and remote). Driven locally by WeaponLoadout and remotely by NetworkShooter.
    /// </summary>
    public class WeaponVisuals : MonoBehaviour
    {
        private Transform weaponMount;
        private GameObject pistolVisual;
        private GameObject rifleVisual;
        private GameObject shotgunVisual;
        private GameObject meleeVisual;

        private Renderer[] weaponRenderers;
        private Material[] standardMaterials;

        private WeaponType currentType = WeaponType.Pistol;
        private bool isVisible = true;
        private float kickTimer;
        private float kickDuration = 0.12f;
        private WeaponType lastKickType = WeaponType.Pistol;

        private readonly Vector3 mountBaseLocalPos = new Vector3(0.42f, 0.25f, 0.48f);

        private void Awake()
        {
            EnsureVisualsBuilt();
            ApplyActiveMesh();
        }

        public void SetEquippedWeapon(WeaponType type)
        {
            if (currentType == type && weaponMount != null) return;
            currentType = type;
            EnsureVisualsBuilt();
            ApplyActiveMesh();
        }

        /// <summary>One look for all four weapons. Null brings back the standard look.</summary>
        public void SetWrap(Material wrap)
        {
            EnsureVisualsBuilt();
            if (weaponRenderers == null)
            {
                weaponRenderers = weaponMount.GetComponentsInChildren<Renderer>(true);
                standardMaterials = new Material[weaponRenderers.Length];
                for (int i = 0; i < weaponRenderers.Length; i++) standardMaterials[i] = weaponRenderers[i].sharedMaterial;
            }

            for (int i = 0; i < weaponRenderers.Length; i++)
            {
                weaponRenderers[i].sharedMaterial = wrap != null ? wrap : standardMaterials[i];
            }
        }

        public void SetVisible(bool visible)
        {
            isVisible = visible;
            if (weaponMount != null)
            {
                weaponMount.gameObject.SetActive(visible);
            }
        }

        public void PlayFireKick(WeaponType type)
        {
            lastKickType = type;
            kickDuration = type == WeaponType.Melee ? 0.22f : 0.11f;
            kickTimer = kickDuration;
        }

        private void Update()
        {
            if (weaponMount == null || !isVisible) return;

            if (kickTimer > 0f)
            {
                kickTimer = Mathf.Max(0f, kickTimer - Time.deltaTime);
                float t = 1f - (kickTimer / Mathf.Max(0.01f, kickDuration));
                float pulse = Mathf.Sin(t * Mathf.PI);

                if (lastKickType == WeaponType.Melee)
                {
                    weaponMount.localPosition = mountBaseLocalPos + new Vector3(-0.18f * pulse, -0.06f * pulse, 0.25f * pulse);
                    weaponMount.localRotation = Quaternion.Euler(35f * pulse, -55f * pulse, 25f * pulse);
                }
                else
                {
                    float kickDist = lastKickType == WeaponType.Shotgun ? 0.14f : 0.07f;
                    float kickPitch = lastKickType == WeaponType.Shotgun ? -16f : -8f;
                    weaponMount.localPosition = mountBaseLocalPos + new Vector3(0f, 0.02f * pulse, -kickDist * pulse);
                    weaponMount.localRotation = Quaternion.Euler(kickPitch * pulse, 0f, 0f);
                }
            }
            else
            {
                weaponMount.localPosition = mountBaseLocalPos;
                weaponMount.localRotation = Quaternion.identity;
            }
        }

        private void EnsureVisualsBuilt()
        {
            if (weaponMount != null) return;

            var existing = transform.Find("WeaponMount");
            if (existing != null)
            {
                weaponMount = existing;
                pistolVisual = weaponMount.Find("Visual_Pistol")?.gameObject;
                rifleVisual = weaponMount.Find("Visual_Rifle")?.gameObject;
                shotgunVisual = weaponMount.Find("Visual_Shotgun")?.gameObject;
                meleeVisual = weaponMount.Find("Visual_Melee")?.gameObject;
                return;
            }

            GameObject mountObj = new GameObject("WeaponMount");
            weaponMount = mountObj.transform;
            weaponMount.SetParent(transform, false);
            weaponMount.localPosition = mountBaseLocalPos;

            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");

            Material darkSteel = CreateMat(shader, new Color(0.22f, 0.24f, 0.28f));
            Material rifleMat = CreateMat(shader, new Color(0.16f, 0.22f, 0.30f));
            Material shotgunMat = CreateMat(shader, new Color(0.38f, 0.24f, 0.14f));
            Material bladeMat = CreateMat(shader, new Color(0.82f, 0.85f, 0.90f));

            pistolVisual = BuildBoxWeapon("Visual_Pistol", new Vector3(0.10f, 0.13f, 0.34f), new Vector3(0f, 0f, 0.10f), darkSteel);
            rifleVisual = BuildBoxWeapon("Visual_Rifle", new Vector3(0.10f, 0.14f, 0.76f), new Vector3(0f, 0f, 0.22f), rifleMat);
            shotgunVisual = BuildBoxWeapon("Visual_Shotgun", new Vector3(0.15f, 0.15f, 0.64f), new Vector3(0f, 0f, 0.18f), shotgunMat);
            meleeVisual = BuildMeleeVisual(bladeMat, darkSteel);
        }

        private GameObject BuildBoxWeapon(string name, Vector3 scale, Vector3 localPos, Material mat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(weaponMount, false);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = localPos;
            body.transform.localScale = scale;

            var rend = body.GetComponent<Renderer>();
            if (rend != null && mat != null)
            {
                rend.sharedMaterial = mat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return root;
        }

        private GameObject BuildMeleeVisual(Material bladeMat, Material handleMat)
        {
            GameObject root = new GameObject("Visual_Melee");
            root.transform.SetParent(weaponMount, false);
            root.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);

            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle";
            Destroy(handle.GetComponent<Collider>());
            handle.transform.SetParent(root.transform, false);
            handle.transform.localPosition = new Vector3(0f, -0.02f, 0.04f);
            handle.transform.localScale = new Vector3(0.06f, 0.08f, 0.18f);
            if (handleMat != null)
            {
                var hr = handle.GetComponent<Renderer>();
                hr.sharedMaterial = handleMat;
                hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            Destroy(blade.GetComponent<Collider>());
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.02f, 0.28f);
            blade.transform.localScale = new Vector3(0.04f, 0.10f, 0.36f);
            if (bladeMat != null)
            {
                var br = blade.GetComponent<Renderer>();
                br.sharedMaterial = bladeMat;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return root;
        }

        private void ApplyActiveMesh()
        {
            if (pistolVisual != null) pistolVisual.SetActive(currentType == WeaponType.Pistol);
            if (rifleVisual != null) rifleVisual.SetActive(currentType == WeaponType.Rifle);
            if (shotgunVisual != null) shotgunVisual.SetActive(currentType == WeaponType.Shotgun);
            if (meleeVisual != null) meleeVisual.SetActive(currentType == WeaponType.Melee);
            if (weaponMount != null) weaponMount.gameObject.SetActive(isVisible);
        }

        private static Material CreateMat(Shader shader, Color color)
        {
            if (shader == null) return null;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            return mat;
        }
    }
}
