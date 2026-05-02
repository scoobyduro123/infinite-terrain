using UnityEngine;
using System.Collections;

public class Pickaxe : MonoBehaviour {

	public Generator gen;
	public PlayerPosition playerPositionScript;
	public Inventory inventory;
	public Transform removeCube;
	public Transform placementCube; // Two cubes are placed in the scene. These are used for placing blocks and removing blocks
	public LayerMask mask;
	public bool useRemoveCube = true;

	private Transform thisTransform;
	private Renderer removeCubeRenderer; // We don't want to look up components every frame!
	private Vector3 fwd;
	private bool canPlaceBlock = true;

	// Use this for initialization
	void Start() {
		thisTransform = transform;
		//Screen.lockCursor = true;
		removeCubeRenderer = removeCube.GetComponent<Renderer> ();
	}

	// Update is called once per frame
	void Update () {
		fwd = transform.TransformDirection (Vector3.forward);
		RaycastHit hitTest;
		if (Physics.Raycast (thisTransform.position, fwd, out hitTest, 5, mask)) {
			if (useRemoveCube)
				removeCubeRenderer.enabled = true;
			
			Vector3 localHitPoint = hitTest.point - (0.2f * hitTest.normal);
			removeCube.position = new Vector3 (Mathf.Floor (localHitPoint.x) + 0.5f, Mathf.Floor (localHitPoint.y) + 0.5f, Mathf.Floor (localHitPoint.z) + 0.5f); // This cube is used for block removal
			Vector3 localHitPoint2 = hitTest.point + (0.2f * hitTest.normal);
			placementCube.position = new Vector3 (Mathf.Floor (localHitPoint2.x) + 0.5f, Mathf.Floor (localHitPoint2.y) + 0.5f, Mathf.Floor (localHitPoint2.z) + 0.5f); // This cube is used for block placement
		} else {
			if (useRemoveCube)
				removeCubeRenderer.enabled = false;
		}

		if (Time.timeScale == 1.0f) {
		
			if (Input.GetMouseButtonDown (0)) {
				fwd = transform.TransformDirection (Vector3.forward);
				RaycastHit hit;
				if (Physics.Raycast (thisTransform.position, fwd, out hit, 5, mask)) {
					Vector3[] vectors = new Vector3[2];
					vectors [0] = removeCube.position; // use our remove cube's position as a reference as to where we'll be digging
					vectors [1] = new Vector3 (0, 0, 0); // Create a vector3 variable array and store the position in the first vector3, and the block type in the second vector3's x component
					hit.transform.SendMessageUpwards ("UpdateBlock", vectors, SendMessageOptions.DontRequireReceiver); // Send a message to the needef chunk game object, telling it to delete the given block
				}
			}
			if (Input.GetMouseButtonDown (1) && inventory.itemLibrary [inventory.selection - 1].blockIndex > -1) {
				// Place the block we have selected in our inventory
				fwd = transform.TransformDirection (Vector3.forward);
				canPlaceBlock = true;
				for (int i = 0; i < playerPositionScript.occupiedSpaces.Count; i++) {
					if ((Vector3)playerPositionScript.occupiedSpaces [i] == placementCube.position) {
						canPlaceBlock = false; // This position is occupied by the player... cancel block placement
						break;
					}
				}

				RaycastHit hit2;
				if (Physics.Raycast (thisTransform.position, fwd, out hit2, 5, mask) && canPlaceBlock) {
					Vector3[] vectors2 = new Vector3[2];
					vectors2 [0] = placementCube.position;
					vectors2 [1] = new Vector3 (inventory.itemLibrary [inventory.selection - 1].blockIndex, 0, 0);
					hit2.transform.SendMessageUpwards ("UpdateBlock", vectors2, SendMessageOptions.DontRequireReceiver); // Place block
				}
			}
		}
	}
}
