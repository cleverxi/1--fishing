using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class PlayerBeacon : MonoBehaviour
    {
        [SerializeField] private float ringRadius = 2.2f;
        [SerializeField] private float beamHeight = 26f;
        [SerializeField] private Color color = new Color(0.2f, 1f, 0.75f, 1f);

        private Transform ring;
        private Transform beam;
        private Material ringMat;
        private Material beamMat;
        private float t;

        public void SetColor(Color c)
        {
            color = c;
            if (ringMat != null && ringMat.HasProperty("_Color")) ringMat.color = new Color(color.r, color.g, color.b, 1f);
            if (beamMat != null && beamMat.HasProperty("_Color")) beamMat.color = new Color(color.r, color.g, color.b, 1f);
        }

        private void Start()
        {
            var shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Hidden/InternalErrorShader");

            ringMat = new Material(shader);
            if (ringMat.HasProperty("_Color")) ringMat.color = new Color(color.r, color.g, color.b, 1f);

            beamMat = new Material(shader);
            if (beamMat.HasProperty("_Color")) beamMat.color = new Color(color.r, color.g, color.b, 1f);

            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringGo.name = "BeaconRing";
            ring = ringGo.transform;
            ring.SetParent(transform);
            ring.localPosition = new Vector3(0f, 0.02f, 0f);
            ring.localRotation = Quaternion.identity;
            ring.localScale = new Vector3(ringRadius, 0.02f, ringRadius);
            RemoveColliders(ringGo);
            var ringMr = ringGo.GetComponent<MeshRenderer>();
            if (ringMr != null) ringMr.sharedMaterial = ringMat;

            var beamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beamGo.name = "BeaconBeam";
            beam = beamGo.transform;
            beam.SetParent(transform);
            beam.localPosition = new Vector3(0f, beamHeight * 0.5f + 0.2f, 0f);
            beam.localRotation = Quaternion.identity;
            beam.localScale = new Vector3(0.18f, beamHeight * 0.5f, 0.18f);
            RemoveColliders(beamGo);
            var beamMr = beamGo.GetComponent<MeshRenderer>();
            if (beamMr != null) beamMr.sharedMaterial = beamMat;
        }

        private void LateUpdate()
        {
            t += Time.deltaTime;
            if (ring == null) return;
            ring.localRotation = Quaternion.identity;
            if (beam != null) beam.localRotation = Quaternion.identity;

            var pulse = 1f + 0.12f * Mathf.Sin(t * 2.2f);
            ring.localScale = new Vector3(ringRadius, 0.02f, ringRadius) * pulse;
        }

        private static void RemoveColliders(GameObject go)
        {
            var components = go.GetComponents<Component>();
            for (var i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;
                var tn = c.GetType().Name;
                if (!tn.EndsWith("Collider")) continue;
                Destroy(c);
            }
        }
    }
}
