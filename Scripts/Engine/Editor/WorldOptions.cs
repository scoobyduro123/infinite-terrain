using UnityEditor;
using UnityEngine;
using System.Collections;
using System.IO;

[CustomEditor(typeof(Generator))]
public class WorldOptions : Editor {

	private Texture2D _terrainTex;

	public override void OnInspectorGUI() {
		DrawDefaultInspector();
		Generator gen = (Generator)target;

		GUILayout.Label ("World Options:");

		if (GUILayout.Button("Generate Texture")) { // Display a button in the inspector
			_terrainTex = gen.GenerateTexture();

			byte[] bytes = _terrainTex.EncodeToPNG();
			if(!Directory.Exists(Application.dataPath + "/Resources")) 
			AssetDatabase.CreateFolder("Assets", "Resources"); // Create the resources folder if it doesn't exist
			
			File.WriteAllBytes (Application.dataPath + "/Resources/TerrainTexture.png", bytes);
			AssetDatabase.Refresh ();
			AssetDatabase.ImportAsset ("Assets/Resources/TerrainTexture.png");
			gen.ApplyTexture (); // Make our texture
			AssetDatabase.Refresh ();
		}
	}
}