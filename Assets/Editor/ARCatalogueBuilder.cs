using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ARCatalogueBuilder
{
    const string Root = "Assets/Pieces";

    static readonly string[] AllFolders = {
        "VehicleOverview", "V-01_FrontAxle", "V-06_CompleteWheel", "V-07_SportSeat", "V-08_Dashboard",
        "M-01_EngineAndGearboxAssembly", "M-02_EngineBlock", "M-03_CylinderHeadAndCamshafts",
        "M-04_Crankshaft", "M-05_IntakeManifold", "M-06_AuxiliaryPump", "M-07_FluidRailWithFittings",
        "M-08_Pistons", "M-09_ConnectingRods", "M-10_Turbochargers", "M-11_ExhaustManifold",
        "M-12_Intercooler", "M-13_Radiator", "M-14_Injectors", "M-15_SparkPlugs",
        "M-16_FlywheelAndClutch", "M-17_Gearbox"
    };

    static string CodeOf(string folder)
    {
        int i = folder.IndexOf('_');
        return i > 0 ? folder.Substring(0, i) : folder;
    }

    [MenuItem("Tools/AR Catalogue/Build list from Assets-Pieces")]
    public static void Build()
    {
        // 1) créer les dossiers manquants
        var existing = AssetDatabase.GetSubFolders(Root).Select(Path.GetFileName).ToList();
        foreach (string name in AllFolders)
            if (!existing.Any(e => CodeOf(e) == CodeOf(name)))
                AssetDatabase.CreateFolder(Root, name);

        // 2) objet ARCatalogue dans la scène
        ARCatalogue cat = Object.FindObjectOfType<ARCatalogue>();
        if (cat == null)
        {
            GameObject go = new GameObject("ARCatalogue");
            cat = go.AddComponent<ARCatalogue>();
            Undo.RegisterCreatedObjectUndo(go, "Create ARCatalogue");
        }
        Undo.RecordObject(cat, "Build AR list");

        // 3) chemin de la database Vuforia
        string vdir = "Assets/StreamingAssets/Vuforia";
        if (Directory.Exists(vdir))
        {
            string[] xmls = Directory.GetFiles(vdir, "*.xml");
            string pick = xmls.FirstOrDefault(x => x.Contains("Bugatti")) ?? xmls.FirstOrDefault();
            if (pick != null) cat.databasePath = "Vuforia/" + Path.GetFileName(pick);
        }

        // 4) tous les assets images / audios du projet
        var allPaths = AssetDatabase.FindAssets("", new[] { "Assets" })
                                    .Select(AssetDatabase.GUIDToAssetPath).ToList();
        var imgExt = new[] { ".png", ".jpg", ".jpeg" };
        var audExt = new[] { ".mp3", ".wav", ".ogg" };

        var oldParts = cat.parts.ToDictionary(x => x.code, x => x, System.StringComparer.Ordinal);
        var newParts = new List<PartEntry>();

        foreach (string folder in AssetDatabase.GetSubFolders(Root).OrderBy(f => f))
        {
            string folderName = Path.GetFileName(folder);
            string code = CodeOf(folderName);
            string raw = folderName.IndexOf('_') > 0 ? folderName.Substring(folderName.IndexOf('_') + 1) : folderName;

            PartEntry p = new PartEntry();
            p.code = code;
            p.partName = Regex.Replace(raw, "(?<=[a-z])(?=[A-Z])", " ");
            p.targetName = code == "V-06" ? folderName : folderName.ToLower() + "_target";
            p.targetWidth = code == "V-06" ? 0.21f : 0.185f;

            PartEntry old;
            if (oldParts.TryGetValue(code, out old))
            {
                p.targetName = old.targetName;
                p.targetWidth = old.targetWidth;
                p.rotationOffset = old.rotationOffset;
            }

            // modèle 3D
            string modelGuid = AssetDatabase.FindAssets("t:GameObject", new[] { folder }).FirstOrDefault();
            if (modelGuid != null)
                p.model = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(modelGuid));

            // image (n'importe où dans Assets, nom commence par le code)
            string img = allPaths
                .Where(a => imgExt.Contains(Path.GetExtension(a).ToLower()))
                .Where(a =>
                {
                    string n = Path.GetFileNameWithoutExtension(a);
                    return n.StartsWith(code) && !n.ToLower().Contains("_target");
                })
                .OrderByDescending(a => a.StartsWith(folder + "/"))
                .FirstOrDefault();
            if (img != null)
            {
                TextureImporter imp = AssetImporter.GetAtPath(img) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.SaveAndReimport();
                }
                p.image = AssetDatabase.LoadAssetAtPath<Sprite>(img);
            }

            // audio (nom contient le code)
            string aud = allPaths
                .Where(a => audExt.Contains(Path.GetExtension(a).ToLower()))
                .Where(a => Path.GetFileNameWithoutExtension(a).Contains(code))
                .OrderByDescending(a => a.StartsWith(folder + "/"))
                .FirstOrDefault();
            if (aud != null) p.audio = AssetDatabase.LoadAssetAtPath<AudioClip>(aud);

            Debug.Log(code + "  modèle:" + (p.model ? "OK" : "MANQUE")
                           + "  image:" + (p.image ? "OK" : "MANQUE")
                           + "  audio:" + (p.audio ? "OK" : "MANQUE"));
            newParts.Add(p);
        }

        cat.parts = newParts;
        EditorUtility.SetDirty(cat);
        EditorSceneManager.MarkSceneDirty(cat.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ARCatalogue : " + newParts.Count + " pièces. Database = " + cat.databasePath);
    }
}