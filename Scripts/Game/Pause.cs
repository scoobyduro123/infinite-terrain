using UnityEngine;
using System.Collections;

public class Pause : MonoBehaviour {

	private bool paused;

	// Use this for initialization
	void Start () {
	
	}
	
	// Update is called once per frame
	void OnGUI () {
		if (Input.GetKeyDown (KeyCode.Escape)) {
			paused = true;
			Debug.Log (paused);
		}
		if (Input.GetKeyDown (KeyCode.Return)) {
			paused = false;
			Debug.Log (paused);
		}
		if (paused) {
			GUILayout.Label ("Press enter to unpause");
			Cursor.visible = true;
			Time.timeScale = 0.0f;
		} else {
			GUILayout.Label ("Press escape to pause");
			Cursor.visible = false;
			Time.timeScale = 1.0f;
		}
		GUILayout.Label ("Use mouse 1 to break blocks and mouse 2 to place");
		GUILayout.Label ("Use keys 1-5 to select block");
	}
}
