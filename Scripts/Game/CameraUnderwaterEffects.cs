using UnityEngine;
using System.Collections;

public class CameraUnderwaterEffects : MonoBehaviour {

	public Generator gen;
	public MonoBehaviour blur;
	public MonoBehaviour fog;
	private Transform thisTransform;

	// Use this for initialization
	void Start () {
		thisTransform = transform;
	}
	
	// Update is called once per frame
	void Update () {
		if (gen.CameraWater (new Vector3(thisTransform.position.x, thisTransform.position.y - 0.2f, thisTransform.position.z))) {
			blur.enabled = true;
			fog.enabled = true;
		} else {
			blur.enabled = false;
			fog.enabled = false;
		}
	}
}
