using UnityEngine;
using Vuforia;

public class AutoFit : MonoBehaviour
{
    [Header("Taille")]
    [Range(0.1f, 1.5f)] public float fillRatio = 0.7f;   // 70% men largeur dyal target
    public bool useVuforiaSize = true;                    // yqra l'largeur men Vuforia
    public float targetWidth = 0.185f;                    // valeur de secours

    [Header("Orientation")]
    public Vector3 rotationOffset = Vector3.zero;         // rotation zayda (X, Y, Z)

    [Header("Position")]
    public bool sitOnTarget = true;                       // l'modèle kaybqa 7ott 3la l'page
    public float hoverHeight = 0f;                        // irtifa3 fo9 l'page (b mètres)

    [SerializeField, HideInInspector] bool captured;
    [SerializeField, HideInInspector] Quaternion initRot;
    [SerializeField, HideInInspector] Vector3 initScale;

    void Start() => Fit();

    [ContextMenu("Fit Now")]
    public void Fit()
    {
        Transform parent = transform.parent;
        if (parent == null)
        {
            Debug.LogWarning("AutoFit: l'modèle khasso ykoun enfant dyal ImageTarget.");
            return;
        }

        if (!captured)
        {
            initRot = transform.localRotation;
            initScale = transform.localScale;
            captured = true;
        }

        // Largeur dyal target
        float width = targetWidth;
        if (useVuforiaSize)
        {
            var itb = parent.GetComponent<ImageTargetBehaviour>();
            if (itb != null)
            {
                Vector2 s = itb.GetSize();
                if (s.x > 0.0001f) width = s.x;
            }
        }

        // Reset + rotation
        transform.localRotation = Quaternion.Euler(rotationOffset) * initRot;
        transform.localScale = initScale;
        transform.localPosition = Vector3.zero;

        // Scale
        if (!TryGetBounds(parent, out Bounds b)) return;
        float maxSize = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxSize < 1e-6f) return;
        transform.localScale = initScale * ((width * fillRatio) / maxSize);

        // Position
        transform.localPosition = Vector3.zero;
        if (!TryGetBounds(parent, out b)) return;

        Vector3 anchor = sitOnTarget ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
        Vector3 wanted = new Vector3(0f, sitOnTarget ? hoverHeight : 0f, 0f);
        transform.localPosition = wanted - anchor;
    }

    // Bounds dyal kol l'renderers, f l'espace dyal ImageTarget
    bool TryGetBounds(Transform space, out Bounds result)
    {
        result = new Bounds();
        bool has = false;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            Bounds wb = r.bounds;
            Vector3 c = wb.center, e = wb.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c + new Vector3(
                    (i & 1) == 0 ? -e.x : e.x,
                    (i & 2) == 0 ? -e.y : e.y,
                    (i & 4) == 0 ? -e.z : e.z);
                Vector3 p = space.InverseTransformPoint(corner);
                if (!has) { result = new Bounds(p, Vector3.zero); has = true; }
                else result.Encapsulate(p);
            }
        }
        return has;
    }
}