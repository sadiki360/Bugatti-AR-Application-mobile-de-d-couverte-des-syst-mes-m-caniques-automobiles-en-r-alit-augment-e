
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Vuforia;

[System.Serializable]
public class PartEntry
{
    public string code;
    public string partName;
    public string targetName;
    public GameObject model;
    public Sprite image;
    public AudioClip audio;
    public float targetWidth = 0.185f;
    public Vector3 rotationOffset;

    [HideInInspector]
    public GameObject modelInstance;
}

public class ARCatalogue : MonoBehaviour
{
    public string databasePath =
        "Vuforia/BugattiCatalogue.xml";

    [Range(0.1f, 1.5f)]
    public float fillRatio = 0.7f;

    public List<PartEntry> parts =
        new List<PartEntry>();

    private GameObject panel;
    private UnityEngine.UI.Image partImage;
    private TMP_Text titleText;
    private AudioSource audioSource;
    private PartEntry current;
    private bool targetsCreated = false;

    void Awake()
    {
        Canvas canvas = FindObjectOfType<Canvas>();

        if (canvas != null)
        {
            Transform t =
                canvas.transform.Find("InfoPanel");

            if (t != null)
            {
                panel = t.gameObject;

                Transform i = t.Find("PartImage");

                if (i != null)
                    partImage =
                        i.GetComponent<UnityEngine.UI.Image>();

                Transform x = t.Find("TitleText");

                if (x != null)
                    titleText =
                        x.GetComponent<TMP_Text>();
            }
        }

        GameObject am =
            GameObject.Find("AudioManager");

        if (am != null)
            audioSource =
                am.GetComponent<AudioSource>();
    }

    void Start()
    {
        if (panel != null)
            panel.SetActive(false);

        VuforiaApplication.Instance.OnVuforiaStarted +=
            CreateTargets;
    }

    void OnDestroy()
    {
        if (VuforiaApplication.Instance != null)
            VuforiaApplication.Instance.OnVuforiaStarted -=
                CreateTargets;
    }

    void CreateTargets()
    {
        if (targetsCreated) return;
        targetsCreated = true;

        foreach (PartEntry p in parts)
        {
            ImageTargetBehaviour it = null;

            try
            {
                it = VuforiaBehaviour.Instance
                    .ObserverFactory
                    .CreateImageTarget(
                        databasePath,
                        p.targetName);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(e.Message);
            }

            if (it == null)
            {
                Debug.LogWarning(
                    "Target introuvable : " +
                    p.targetName);
                continue;
            }

            it.gameObject.name =
                "Target_" + p.code;

            if (p.model != null)
            {
                p.modelInstance =
                    Instantiate(
                        p.model,
                        it.transform);

                // ARCatalogue handles model size.
                Fit(p);

                ModelInteraction interaction =
                    p.modelInstance
                    .GetComponent<ModelInteraction>();

                if (interaction == null)
                {
                    interaction =
                        p.modelInstance
                        .AddComponent<ModelInteraction>();
                }

                interaction.Configure(
                    p.targetWidth,
                    fillRatio,
                    Vector3.zero);

                interaction.RefreshBaseScale();
                interaction.SetVisible(false);
            }

            PartEntry entry = p;

            it.OnTargetStatusChanged +=
                (behaviour, status) =>
                    OnStatus(entry, status);
        }
    }

    void OnStatus(PartEntry p, TargetStatus s)
    {
        bool visible =
            s.Status == Status.TRACKED ||
            s.Status == Status.EXTENDED_TRACKED;

        if (p.modelInstance != null)
        {
            ModelInteraction interaction =
                p.modelInstance
                .GetComponent<ModelInteraction>();

            if (interaction != null)
                interaction.SetVisible(visible);
        }

        if (visible && current != p)
        {
            current = p;
            Show(p);
        }
        else if (!visible && current == p)
        {
            current = null;
            Hide();
        }
    }

    void Show(PartEntry p)
    {
        if (panel != null)
            panel.SetActive(true);

        if (partImage != null)
            partImage.sprite = p.image;

        if (titleText != null)
            titleText.text =
                p.code + "  " + p.partName;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = p.audio;

            if (p.audio != null)
                audioSource.Play();
        }
    }

    void Hide()
    {
        if (audioSource != null)
            audioSource.Stop();

        if (panel != null)
            panel.SetActive(false);
    }

    void Fit(PartEntry p)
    {
        Transform t =
            p.modelInstance.transform;

        t.localRotation =
            Quaternion.Euler(p.rotationOffset) *
            t.localRotation;

        Bounds b;

        if (!GetBounds(
            t.parent,
            p.modelInstance,
            out b))
            return;

        float max = Mathf.Max(
            b.size.x,
            Mathf.Max(
                b.size.y,
                b.size.z));

        if (max < 1e-6f)
            return;

        t.localScale *=
            (p.targetWidth * fillRatio) / max;

        if (!GetBounds(
            t.parent,
            p.modelInstance,
            out b))
            return;

        t.localPosition += new Vector3(
            -b.center.x,
            -b.min.y,
            -b.center.z);
    }

    bool GetBounds(
        Transform space,
        GameObject go,
        out Bounds result)
    {
        result = new Bounds();
        bool has = false;

        foreach (Renderer r in
            go.GetComponentsInChildren<Renderer>())
        {
            Vector3 c = r.bounds.center;
            Vector3 e = r.bounds.extents;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c +
                    new Vector3(
                        (i & 1) == 0 ? -e.x : e.x,
                        (i & 2) == 0 ? -e.y : e.y,
                        (i & 4) == 0 ? -e.z : e.z);

                Vector3 pt =
                    space.InverseTransformPoint(corner);

                if (!has)
                {
                    result = new Bounds(
                        pt,
                        Vector3.zero);

                    has = true;
                }
                else
                {
                    result.Encapsulate(pt);
                }
            }
        }

        return has;
    }
}
