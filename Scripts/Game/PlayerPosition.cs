using UnityEngine;
using System.Collections;

public class PlayerPosition : MonoBehaviour {

	public Generator gen;
	public CharacterMotor playerMovement;
	public ArrayList occupiedSpaces = new ArrayList (1);
	private Transform thisTransform;

	private float normalSpeed; // Store our regular traits
	private float normalGravity;
	public float waterSpeed = 3.0f;
	public float waterGravity = 5.0f;

	// Use this for initialization
	void Start () {
		normalSpeed = playerMovement.movement.maxForwardSpeed;
		normalGravity = playerMovement.movement.gravity;
		thisTransform = transform;
	}
	
	// Update is called once per frame
	void Update () {
		occupiedSpaces = gen.TestPlayerPosition (thisTransform.position, new Vector3 (1, 2, 1));

		if (gen.PlayerBouyancy (thisTransform.position, new Vector3 (1, 2, 1))) { // Change our movement speed in water
			playerMovement.movement.maxForwardSpeed = waterSpeed;
			playerMovement.movement.gravity = waterGravity;
		} else {
			playerMovement.movement.maxForwardSpeed = normalSpeed;
			playerMovement.movement.gravity = normalGravity;
		}
	}

	/*void OnDrawGizmos() {
		for (int i = 0; i < occupiedSpaces.Count; i++) {
			Gizmos.color = new Color(1, 0, 0, 0.5f);
			Gizmos.DrawCube((Vector3)occupiedSpaces[i], new Vector3(1, 1, 1));
		}
	}*/
}
