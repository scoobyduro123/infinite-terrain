using UnityEngine;
using System.Collections;
using UnityEditor;

public class TexturePostProcessor : AssetPostprocessor
{
	void OnPostprocessTexture(Texture2D texture)
	{
		TextureImporter importer = assetImporter as TextureImporter;
		importer.textureType = TextureImporterType.Default;
		importer.isReadable = true;
		importer.anisoLevel = 1;
		importer.wrapMode = TextureWrapMode.Clamp;
		importer.filterMode = FilterMode.Point;
		importer.mipmapEnabled = false;

		Object asset = AssetDatabase.LoadAssetAtPath(importer.assetPath, typeof(Texture2D));
		if (asset)
		{
			EditorUtility.SetDirty(asset);
		}
		else
		{
			importer.textureType = TextureImporterType.Default;
			importer.isReadable = true;
			texture.anisoLevel = 1;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.filterMode = FilterMode.Point;
			importer.mipmapEnabled = false;
		} 
	}
}
