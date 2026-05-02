using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class LoadingScreen : MonoBehaviour {

	public Transform player;
	public Generator generator;
	public RectTransform loadingBar;
	public float maxWidth = 200.0f;
	public float curProgress = 0.0f; // 0 = 0%, 1 = 100%
	public Text text;

	// Use this for initialization
	void Start () {
		
	}
	
	// Update is called once per frame
	void Update () {
		loadingBar.sizeDelta = new Vector2(maxWidth * curProgress, 10);

		if (curProgress >= 1.0f) {
			for (int i = (int)(generator.worldSize.y - 1f); i > 0; i--) {
				if (generator.GetBlock (new Vector3 (generator.worldSize.x / 2, (float)i, generator.worldSize.z / 2)) != 0) {
					player.position = new Vector3 (generator.worldSize.x / 2, i + 4, generator.worldSize.z / 2); // Spawn our player at the center of the world
					player.gameObject.SetActive(true);
					break;
				}
			}
			Destroy (this.gameObject);
		}
	}
}
