using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PartInfo : MonoBehaviour
{
    [Header("Données de la pièce")]
    public string code = "M-14";
    public string partName = "Injectors";
    public Sprite image;
    public new AudioClip audio;

    [Header("UI (partagée) - rempli automatiquement si vide")]
    public GameObject panel;
    public Image partImage;
    public TMP_Text titleText;
    public AudioSource audioSource;

    void Awake()
    {
        if (panel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                Transform t = canvas.transform.Find("InfoPanel");
                if (t != null) panel = t.gameObject;
            }
        }

        if (panel != null)
        {
            if (partImage == null)
            {
                Transform t = panel.transform.Find("PartImage");
                if (t != null) partImage = t.GetComponent<Image>();
            }
            if (titleText == null)
            {
                Transform t = panel.transform.Find("TitleText");
                if (t != null) titleText = t.GetComponent<TMP_Text>();
            }
        }

        if (audioSource == null)
        {
            GameObject am = GameObject.Find("AudioManager");
            if (am != null) audioSource = am.GetComponent<AudioSource>();
        }
    }

    public void OnFound()
    {
        if (panel != null) panel.SetActive(true);
        if (partImage != null) partImage.sprite = image;
        if (titleText != null) titleText.text = code + "  " + partName;

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = audio;
            audioSource.Play();
        }
    }

    public void OnLost()
    {
        if (audioSource != null) audioSource.Stop();
        if (panel != null) panel.SetActive(false);
    }
}