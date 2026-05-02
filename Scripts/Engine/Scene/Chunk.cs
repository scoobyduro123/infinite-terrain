using UnityEngine;
using System.Collections;

public class Chunk : MonoBehaviour {

	// The world is divided up into chunks to optimise performance.
	// This script handles those chunks.

	[System.Serializable]
	public class Block {
		public string name;
		public int up;
		public int down;
		public int north;
		public int south;
		public int west;
		public int east;
	}

	public Generator generator;

	public Vector3 position; // This chunk's position among everything else
	public Vector3 blockSize; // Amount of blocks this chunk contains per dimension

	public GameObject landMesh;
	public GameObject liquidMesh;

	private MeshCollider land_mc;
	private MeshFilter land_mf;
	private MeshFilter liquid_mf;

	public bool waterSpreads = true;
	public float waterSpreadInterval = 0.8f;

	[HideInInspector]
	public int textureSize = 16; // 16 x 16 = 256 textures in the atlas
	public Block[] blocks = new Block[1];

	public Texture terrainTexture;
	public Renderer myRenderer;

	[HideInInspector]
	public Transform myTransform; // Cache component lookup

	public Transform playerObj;

	[HideInInspector]
	public bool generated;

	public class WaterSpreadData {
		public Vector3 spaceToFill;
		public int waterValue; // Determines the height of the water. Must be between 11 and 20
	}

	int waterLevels = 10;

	public ArrayList spacesToFill = new ArrayList(1); // A list of the spaces water will spread to

	// Use this for initialization
	void Start () {
		OnInstantiate ();
	}

	public void OnInstantiate() {
		// Cache component lookups
		myTransform = transform;
		land_mc = landMesh.GetComponent<MeshCollider>();
		land_mf = landMesh.GetComponent<MeshFilter>();

		liquid_mf = liquidMesh.GetComponent<MeshFilter>();
	}

	/* Called by our pickaxe script.
	 * This method tells nearby chunks to update if needed
	*/
	public void UpdateBlock(Vector3[] placementInfo) {
		// placementInfo[0] contains position information
		// placementInfo[1].x contains info for our new block

		int blockType = (int)placementInfo[1].x;
		if ((int)placementInfo[0].y-0.5f>0)
			generator.UpdateBlock(new Vector3(Mathf.RoundToInt ((float)placementInfo[0].x-0.5f), Mathf.RoundToInt ((float)placementInfo[0].y-0.5f), Mathf.RoundToInt ((float)placementInfo[0].z-0.5f)), blockType, false); // Replace this block!

		// If this placement position is on the border of two different chunks, we need to tell both chunks to update
		if ((float)placementInfo[0].x-0.5f - (((int)blockSize.x) * position.x) == (int)blockSize.x - 1 || (float)placementInfo[0].x-0.5f - (((int)blockSize.x) * position.x) == (int)blockSize.x) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x + 1, position.y, position.z));
		}
		if ((float)placementInfo[0].x-0.5f - (((int)blockSize.x) * position.x) == 0 || (float)placementInfo[0].x-0.5f - (((int)blockSize.x) * position.x) == -1) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x - 1, position.y, position.z));
		}
		if ((float)placementInfo[0].y-0.5f - (((int)blockSize.y) * position.y) == (int)blockSize.y - 1 || (float)placementInfo[0].y-0.5f - (((int)blockSize.y) * position.y) == (int)blockSize.y) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x, position.y + 1, position.z));
		}
		if ((float)placementInfo[0].y-0.5f - (((int)blockSize.y) * position.y) == 0 || (float)placementInfo[0].y-0.5f - (((int)blockSize.y) * position.y) == -1) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x, position.y - 1, position.z));
		}
		if ((float)placementInfo[0].z-0.5f - (((int)blockSize.z) * position.z) == (int)blockSize.z - 1 || (float)placementInfo[0].z-0.5f - (((int)blockSize.z) * position.z) == (int)blockSize.z) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x, position.y, position.z + 1));
		}
		if ((float)placementInfo[0].z-0.5f - (((int)blockSize.z) * position.z) == 0 || (float)placementInfo[0].z-0.5f - (((int)blockSize.z) * position.z) == -1) {
			generator.UpdateChunkLandMesh(new Vector3 (position.x, position.y, position.z - 1));
		}
		BuildLandMesh();
		BuildLiquidMesh();
	}

	void SpreadWater(Vector3 coord, int waterValue) {
		generator.UpdateBlock(coord, waterValue, false);

		// Much like the mothod above... We need to update nearby chunks as well
		if ((int)coord.x - (((int)blockSize.x) * position.x) == (int)blockSize.x - 1 || (int)coord.x - (((int)blockSize.x) * position.x) == (int)blockSize.x) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x + 1, position.y, position.z));
		}
		if ((int)coord.x - (((int)blockSize.x) * position.x) == 0 || (int)coord.x - (((int)blockSize.x) * position.x) == -1) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x - 1, position.y, position.z));
		}
		if ((int)coord.y - (((int)blockSize.y) * position.y) == (int)blockSize.y - 1 || (int)coord.y - (((int)blockSize.y) * position.y) == (int)blockSize.y) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x, position.y + 1, position.z));
		}
		if ((int)coord.y - (((int)blockSize.y) * position.y) == 0 || (int)coord.y - (((int)blockSize.y) * position.y) == -1) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x, position.y - 1, position.z));
		}
		if ((int)coord.z - (((int)blockSize.z) * position.z) == (int)blockSize.z - 1 || (int)coord.z - (((int)blockSize.z) * position.z) == (int)blockSize.z) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x, position.y, position.z + 1));
		}
		if ((int)coord.z - (((int)blockSize.z) * position.z) == 0 || (int)coord.z - (((int)blockSize.z) * position.z) == -1) {
			generator.UpdateChunkLiquidMesh(new Vector3 (position.x, position.y, position.z - 1));
		}
	}

	private Vector2 texturePosition;

	public void BuildLandMesh() {

		int curXPos;
		int curYPos;
		int curZPos;
		int vertexIndex;
		ArrayList vertices = new ArrayList(1);
		ArrayList uv = new ArrayList(1);
		ArrayList triangles = new ArrayList(1);
		for (int x = 0; x < (int)blockSize.x; x++)
		{
			for (int y = 0; y < (int)blockSize.y; y++)
			{
				for (int z = 0; z < (int)blockSize.z; z++)
				{
					curXPos = (int)(position.x * (int)blockSize.x) + x;
					curYPos = (int)(position.y * (int)blockSize.y) + y;
					curZPos = (int)(position.z * (int)blockSize.z) + z;

					// Experimental code
					/*if (generator.GetBlock (new Vector3 (curXPos, curYPos, curZPos)) == 21) {
						Transform torch = (Transform)Instantiate (torchPrefab, new Vector3 (curXPos + 0.5f, curYPos + 0.5f, curZPos + 0.5f), Quaternion.identity);
						torch.parent = transform;
					}*/

					if (generator.GetBlock(new Vector3(curXPos, curYPos, curZPos)) > 0 && generator.GetBlock(new Vector3(curXPos, curYPos, curZPos)) <= 9) {
						// -Z face
						vertexIndex = vertices.Count;

						if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) == 0 || (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) >= 10 && generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) <= 20) || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) == 4 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) == 100 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) == 21) {
							// -Z face
							vertices.Add(new Vector3(x, y, z));
							vertices.Add(new Vector3(x + 1, y + 1, z));
							vertices.Add(new Vector3(x + 1, y, z));
							vertices.Add(new Vector3(x, y + 1, z));

							for (int i = 0; i < blocks.Length; i++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i].south].position; // Get the selected texture for this side
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize)); // Add uvs
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									break;
								}
							}

							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex+1);
							triangles.Add(vertexIndex+2);

							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex+3);
							triangles.Add(vertexIndex+1);
							
							vertexIndex += 4;
						}
						if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos+1)) == 0 || (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) >= 10 && generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) <= 20) || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) == 4 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) == 100 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) == 21) {
							// Z face
							vertices.Add(new Vector3(x, y, z + 1));
							vertices.Add(new Vector3(x + 1, y + 1, z + 1));
							vertices.Add(new Vector3(x + 1, y, z + 1));
							vertices.Add(new Vector3(x, y + 1, z + 1));

							for (int i2 = 0; i2 < blocks.Length; i2++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i2) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i2].north].position;
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									break;
								}
							}
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 2);
							triangles.Add(vertexIndex + 1);
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 3);
							
							
							vertexIndex += 4;
						}
						if (generator.GetBlock(new Vector3(curXPos,curYPos -1,curZPos)) == 0 || (generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) >= 10 && generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) <= 20) || generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) == 4 || generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) == 100 || generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) == 21) {
							// -Y face
							vertices.Add(new Vector3(x, y, z));
							vertices.Add(new Vector3(x + 1, y, z + 1));
							vertices.Add(new Vector3(x + 1, y, z));
							vertices.Add(new Vector3(x, y, z + 1));

							for (int i3 = 0; i3 < blocks.Length; i3++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i3) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i3].down].position;
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									break;
								}
							}
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 2);
							triangles.Add(vertexIndex + 1);
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 3);
							
							vertexIndex += 4;
						}
					
						// Y face
						if (generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) == 0 || (generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) >= 10 && generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) <= 20) || generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) == 4 || generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) == 100 || generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) == 21) {
							
							vertices.Add(new Vector3(x, y + 1, z));
							vertices.Add(new Vector3(x + 1, y + 1, z + 1));
							vertices.Add(new Vector3(x + 1, y + 1, z));
							vertices.Add(new Vector3(x, y + 1, z + 1));

							for (int i4 = 0; i4 < blocks.Length; i4++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i4) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i4].up].position;
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									break;
								}
							}
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 2);
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 3);
							triangles.Add(vertexIndex + 1);
							
							vertexIndex += 4;
						}

						if (generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 0 || (generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) >= 10 && generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) <= 20) || generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 4 || generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 100 || generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 21) {
							// -X face
							vertices.Add(new Vector3(x, y, z));
							vertices.Add(new Vector3(x, y + 1, z + 1));
							vertices.Add(new Vector3(x, y + 1, z));
							vertices.Add(new Vector3(x, y, z + 1));

							for (int i5 = 0; i5 < blocks.Length; i5++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i5) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i5].west].position;
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize));
									break;
								}
							}
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 3);
							triangles.Add(vertexIndex + 1);
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 2);
							
							vertexIndex += 4;
						}

						if (generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) == 0 || (generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) >= 10 && generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) <= 20) || generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) == 4 || generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) == 100 || generator.GetBlock(new Vector3(curXPos + 1,curYPos,curZPos)) == 21) {
							// X face
							vertices.Add(new Vector3(x + 1, y, z));
							vertices.Add(new Vector3(x + 1, y + 1, z + 1));
							vertices.Add(new Vector3(x + 1, y + 1, z));
							vertices.Add(new Vector3(x + 1, y, z + 1));

							for (int i6 = 0; i6 < blocks.Length; i6++)
							{
								if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos)) - 1 == i6) {
									texturePosition = (Vector2)generator.textures[(int)blocks[i6].east].position;
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)texturePosition.y/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)texturePosition.x/textureSize, (float)(texturePosition.y + 1)/textureSize));
									uv.Add(new Vector2((float)(texturePosition.x + 1)/textureSize, (float)texturePosition.y/textureSize));
									break;
								}
							}
								
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 3);
								
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 2);
							triangles.Add(vertexIndex + 1);
						}
					}
				}
			}
		}

		AssignLandMesh (vertices, triangles, uv);
	}

	void AssignLandMesh(ArrayList vertices, ArrayList triangles, ArrayList uv) {
		// Build the Mesh:
		Mesh mesh = new Mesh ();
		land_mf.mesh = mesh;

		// Convert the arrays into more compatible formats
		Vector3[] vertsBuiltin = (Vector3[])vertices.ToArray (typeof(Vector3));
		int[] trianglesBuiltin = (int[])triangles.ToArray (typeof(int));
		Vector2[] uvBuiltin = (Vector2[])uv.ToArray (typeof(Vector2));
		
		mesh.vertices = vertsBuiltin;
		mesh.triangles = trianglesBuiltin;
		mesh.uv = uvBuiltin;
		mesh.RecalculateNormals();
		mesh.Optimize ();
		land_mc.sharedMesh = mesh;
	}

	float lastLiquidUpdate = -10.0f;
	bool updateflag = false;
	WaterSpreadData spreadData = new WaterSpreadData();

	/* In order to deal with water spread, we must run through the array of empty spaces we have collected in our BuildLiquidMesh method and add water data into those spaces accordingly */
	void Update () {
		//Debug.Log (spacesToFill.Count);
		if (spacesToFill.Count > 0 && Time.time > lastLiquidUpdate + waterSpreadInterval && generated && waterSpreads) {
			updateflag = false;

			for (int iw = 0; iw < spacesToFill.Count; iw++) {
				SpreadWater((spacesToFill[iw] as WaterSpreadData).spaceToFill, (spacesToFill[iw] as WaterSpreadData).waterValue); // If there are spaces for our water to spread to...
				updateflag = true; // We have filled spaces with water. We must update the mesh
			}

			if (updateflag)
				BuildLiquidMesh ();

			lastLiquidUpdate = Time.time;
		}
	}

	/*void OnDrawGizmos() {
		for (int i = 0; i < spacesToFill.Count; i++) {
			Gizmos.color = new Color(1, 0, 0, 0.5f);
			Gizmos.DrawCube((spacesToFill[i] as WaterSpreadData).spaceToFill, new Vector3(1, 1, 1));
		}
	}*/

	/* We need to know the height of the adjacent water voxels so we can adjust vertex height to avoid creating holes in the mesh */

	int TestWaterHeight(int localHeight, int xPos, int yPos, int zPos, int xDir, int zDir) {
		int highestWater;
		highestWater = localHeight;

		if ((generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos)) >= 11 && generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos)) <= 20) && generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos)) > highestWater) {
			highestWater = generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos));
		}
		if ((generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos + zDir)) >= 11 && generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos + zDir)) <= 20) && generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos + zDir)) > highestWater) {
			highestWater = generator.GetBlock (new Vector3 (xPos + xDir, yPos, zPos + zDir));
		}
		if ((generator.GetBlock (new Vector3 (xPos, yPos, zPos + zDir)) >= 11 && generator.GetBlock (new Vector3 (xPos, yPos, zPos + zDir)) <= 20) && generator.GetBlock (new Vector3 (xPos, yPos, zPos + zDir)) > highestWater) {
			highestWater = generator.GetBlock (new Vector3 (xPos, yPos, zPos + zDir));
		}
		return highestWater - 1;
	}

	public void BuildLiquidMesh() {
		spacesToFill.Clear();
		
		int vertexIndex;
		int curBlock;
		int curXPos;
		int curYPos;
		int curZPos;
		spreadData = new WaterSpreadData();
		ArrayList vertices = new ArrayList(1);
		ArrayList uv = new ArrayList(1);
		ArrayList triangles = new ArrayList(1);
		for (int x = 0; x < (int)blockSize.x; x++)
		{
			for (int y = 0; y < (int)blockSize.y; y++)
			{
				for (int z = 0; z < (int)blockSize.z; z++)
				{
					curXPos = (int)(position.x * (int)blockSize.x) + x;
					curYPos = (int)(position.y * (int)blockSize.y) + y;
					curZPos = (int)(position.z * (int)blockSize.z) + z;
					curBlock = generator.GetBlock (new Vector3 (curXPos, curYPos, curZPos));

					if (generator.GetBlock(new Vector3(curXPos, curYPos, curZPos)) >= 11 && generator.GetBlock(new Vector3(curXPos, curYPos, curZPos)) <= 20) {
						curBlock = generator.GetBlock (new Vector3 (curXPos, curYPos, curZPos));
						// -Z face
						vertexIndex = vertices.Count;
						
						if (z + (position.z * (int)blockSize.z) > 0) {
							if (curBlock > 13 && (generator.GetBlock (new Vector3 (curXPos, curYPos, curZPos - 1)) == 0) && ((generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 0 && generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) < 11) || generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 20) && waterSpreads) {
								spreadData.spaceToFill = new Vector3 (curXPos, curYPos, curZPos - 1);
								spreadData.waterValue = curBlock - 2;  // If you want the water to spread further... use curBlock - 1
								spacesToFill.Add (spreadData); // Empty spaces are added to an array
								spreadData = new WaterSpreadData (); // Reset the spread data for later use
							}

							if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos-1)) == 0 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos - 1)) == 4) {
								// -Z face

								if (generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) >= 11 && generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) <= 20) {
									vertices.Add(new Vector3(x, y, z));
									vertices.Add(new Vector3(x + 1, y + 1.0f, z));
									vertices.Add(new Vector3(x + 1, y, z));
									vertices.Add(new Vector3(x, y + 1.0f, z));
								}
								else {
									vertices.Add(new Vector3(x, y, z));
									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) <= 20) {
										vertices.Add(new Vector3(x + 1, y + 1.0f, z));
									}
									else {
										vertices.Add(new Vector3(x + 1, y + (1.0f * (TestWaterHeight(curBlock, curXPos, curYPos, curZPos, 1, -1) - waterLevels) / waterLevels), z));
									}
									vertices.Add(new Vector3(x + 1, y, z));
									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) <= 20) {
										vertices.Add(new Vector3(x, y + 1.0f, z));
									}
									else {
										vertices.Add(new Vector3(x, y + (1.0f * (TestWaterHeight(curBlock, curXPos, curYPos, curZPos, -1, -1) - waterLevels) / waterLevels), z));
									}
								}

								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex+1);
								triangles.Add(vertexIndex+2);

								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex+3);
								triangles.Add(vertexIndex+1);
								
								vertexIndex += 4;
							}
						}
						
						if (curZPos < generator.worldSize.z - 1) {
							if (curBlock > 13 && (generator.GetBlock (new Vector3 (curXPos, curYPos, curZPos + 1)) == 0) && ((generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 0 && generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) < 11) || generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 20) && waterSpreads) {
									spreadData.spaceToFill = new Vector3 (curXPos, curYPos, curZPos + 1);
									spreadData.waterValue = curBlock - 2;
									spacesToFill.Add (spreadData);
									spreadData = new WaterSpreadData ();
							}

							if (generator.GetBlock(new Vector3(curXPos,curYPos,curZPos+1)) == 0 || generator.GetBlock(new Vector3(curXPos,curYPos,curZPos + 1)) == 4) {
								// Z face
								if (generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) >= 11 && generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) <= 20) {
									vertices.Add(new Vector3(x, y, z + 1));
									vertices.Add(new Vector3(x + 1, y + 1.0f, z + 1));
									vertices.Add(new Vector3(x + 1, y, z + 1));
									vertices.Add(new Vector3(x, y + 1.0f, z + 1));
								}
								else {
									vertices.Add(new Vector3(x, y, z + 1));
									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) <= 20) {
										vertices.Add(new Vector3(x + 1, y + 1.0f, z + 1));
									}
									else {
										vertices.Add(new Vector3(x + 1, y + (1.0f * (TestWaterHeight(curBlock, curXPos, curYPos, curZPos, 1, 1) - waterLevels) / waterLevels), z + 1));
									}
									vertices.Add(new Vector3(x + 1, y, z + 1));
									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) <= 20) {
										vertices.Add (new Vector3 (x, y + 1.0f, z + 1));
									}
									else {
										vertices.Add(new Vector3(x, y + (1.0f * (TestWaterHeight(curBlock, curXPos, curYPos, curZPos, -1, 1) - waterLevels) / waterLevels), z + 1));
									}
								}
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 2);
								triangles.Add(vertexIndex + 1);
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 1);
								triangles.Add(vertexIndex + 3);

								vertexIndex += 4;
							}
						}

						if (y + (position.y * (int)blockSize.y) > 0) {
							if (generator.GetBlock(new Vector3(curXPos,curYPos -1,curZPos)) == 0 || generator.GetBlock(new Vector3(curXPos,curYPos - 1,curZPos)) == 4) {
								// -Y face
								vertices.Add(new Vector3(x, y, z));
								vertices.Add(new Vector3(x + 1, y, z + 1));
								vertices.Add(new Vector3(x + 1, y, z));
								vertices.Add(new Vector3(x, y, z + 1));
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 2);
								triangles.Add(vertexIndex + 1);
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 1);
								triangles.Add(vertexIndex + 3);
								
								vertexIndex += 4;

								if (waterSpreads) {
									spreadData.spaceToFill = new Vector3 (curXPos, curYPos - 1, curZPos);
									spreadData.waterValue = 20;
									spacesToFill.Add (spreadData);
									//SpreadWater (spreadData.spaceToFill, spreadData.waterValue);
									spreadData = new WaterSpreadData ();
								}
						}
						
						// Y face
						if (curYPos < generator.worldSize.y - 1) {
								if (generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) < 10 || generator.GetBlock(new Vector3(curXPos,curYPos + 1,curZPos)) > 20) {

									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) <= 20) {
										vertices.Add (new Vector3 (x, y + 1.0f, z)); // There is water one unit up nearby. We must make this face adjust
									} else {
										vertices.Add (new Vector3 (x, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, -1, -1) - waterLevels) / waterLevels), z));
									}
										
									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) <= 20) {
										vertices.Add (new Vector3 (x + 1, y + 1.0f, z + 1));
									} else {
										vertices.Add (new Vector3 (x + 1, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, 1, 1) - waterLevels) / waterLevels), z + 1));
									}

									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) <= 20) {
										vertices.Add (new Vector3 (x + 1, y + 1.0f, z));
									} else {
										vertices.Add (new Vector3 (x + 1, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, 1, -1) - waterLevels) / waterLevels), z));
									}

									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) <= 20) {
										vertices.Add (new Vector3 (x, y + 1.0f, z + 1));
									} else {
										vertices.Add (new Vector3 (x, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, -1, 1) - waterLevels) / waterLevels), z + 1));
									}
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 1);
								triangles.Add(vertexIndex + 2);
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 3);
								triangles.Add(vertexIndex + 1);
								
								vertexIndex += 4;
							}
						}
						
						else {
								if (generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) >= 11 && generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) <= 20) {

									vertices.Add(new Vector3(x, y + 1.0f, z));
									vertices.Add(new Vector3(x + 1, y + 1.0f, z + 1));
									vertices.Add(new Vector3(x + 1, y + 1.0f, z));
									vertices.Add(new Vector3(x, y + 1.0f, z + 1));
								}
							else {
									vertices.Add(new Vector3(x, y + (1.0f * (curBlock - 10) / 10), z));
									vertices.Add (new Vector3 (x + 1, y + (1.0f * (curBlock - 10) / 10), z + 1));
									vertices.Add(new Vector3(x + 1, y + (1.0f * (curBlock - 10) / 10), z));
									vertices.Add(new Vector3(x, y + (1.0f * (curBlock - 10) / 10), z + 1));
							}
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 1);
							triangles.Add(vertexIndex + 2);
							
							triangles.Add(vertexIndex);
							triangles.Add(vertexIndex + 3);
							triangles.Add(vertexIndex + 1);
							
							vertexIndex += 4;
						}

							if (x + (position.x * (int)blockSize.x) > 0) {
								if (curBlock > 13 && (generator.GetBlock (new Vector3 (curXPos - 1, curYPos, curZPos)) == 0) && ((generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 0 && generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) < 11) || generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 20) && waterSpreads) {
									spreadData.spaceToFill = new Vector3 (curXPos - 1, curYPos, curZPos);
									spreadData.waterValue = curBlock - 2; // Lower the water
									spacesToFill.Add (spreadData);
									spreadData = new WaterSpreadData ();
								}

								if (generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 0 || generator.GetBlock(new Vector3(curXPos - 1,curYPos,curZPos)) == 4) {
									// -X face

								if (generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) >= 11 && generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) <= 20) {
									vertices.Add(new Vector3(x, y, z));
									vertices.Add(new Vector3(x, y + 1.0f, z + 1));
									vertices.Add(new Vector3(x, y + 1.0f, z));
									vertices.Add(new Vector3(x, y, z + 1));
								}
								else {
									vertices.Add(new Vector3(x, y, z));

									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, 1) <= 20) {
										vertices.Add (new Vector3 (x, y + 1.0f, z + 1));
									}
									else {
										vertices.Add (new Vector3 (x, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, -1, 1) - waterLevels) / waterLevels), z + 1));
									}

									if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, -1, -1) <= 20) {
										vertices.Add (new Vector3 (x, y + 1.0f, z)); //
									} else {
										vertices.Add (new Vector3 (x, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, -1, -1) - waterLevels) / waterLevels), z)); //
									}
									vertices.Add(new Vector3(x, y, z + 1));
								}
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 3);
								triangles.Add(vertexIndex + 1);
								
								triangles.Add(vertexIndex);
								triangles.Add(vertexIndex + 1);
								triangles.Add(vertexIndex + 2);
								
								vertexIndex += 4;
							}
						}
						if (curXPos < generator.worldSize.x - 1) {
								if (curBlock > 13 && (generator.GetBlock (new Vector3 (curXPos + 1, curYPos, curZPos)) == 0) && ((generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 0 && generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) < 11) || generator.GetBlock (new Vector3 (curXPos, curYPos - 1, curZPos)) > 20) && waterSpreads) {
									spreadData.spaceToFill = new Vector3 (curXPos + 1, curYPos, curZPos);
									spreadData.waterValue = curBlock - 2;
									spacesToFill.Add (spreadData);
									spreadData = new WaterSpreadData ();
								}

								if (generator.GetBlock (new Vector3 (curXPos + 1, curYPos, curZPos)) == 0 || generator.GetBlock (new Vector3 (curXPos + 1, curYPos, curZPos)) == 4) {
									// X face

									if (generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) >= 11 && generator.GetBlock (new Vector3 (curXPos, curYPos + 1, curZPos)) <= 20) {
										vertices.Add (new Vector3 (x + 1, y, z));
										vertices.Add (new Vector3 (x + 1, y + 1.0f, z + 1));
										vertices.Add (new Vector3 (x + 1, y + 1.0f, z));
										vertices.Add (new Vector3 (x + 1, y, z + 1));
									} else {
										vertices.Add (new Vector3 (x + 1, y, z));

										if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, 1) <= 20) {
											vertices.Add (new Vector3 (x + 1, y + 1.0f, z + 1));
										} else {
											vertices.Add (new Vector3 (x + 1, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, 1, 1) - waterLevels) / waterLevels), z + 1));
										}
										if (TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) >= 11 && TestWaterHeight (10, curXPos, curYPos + 1, curZPos, 1, -1) <= 20) {
											vertices.Add (new Vector3 (x + 1, y + 1.0f, z));
										} else {
											vertices.Add (new Vector3 (x + 1, y + (1.0f * (TestWaterHeight (curBlock, curXPos, curYPos, curZPos, 1, -1) - waterLevels) / waterLevels), z));
										}

										vertices.Add (new Vector3 (x + 1, y, z + 1));
									}
								
									triangles.Add (vertexIndex);
									triangles.Add (vertexIndex + 1);
									triangles.Add (vertexIndex + 3);
								
									triangles.Add (vertexIndex);
									triangles.Add (vertexIndex + 2);
									triangles.Add (vertexIndex + 1);
								}
							}
						}
					}
				}
			}
		}
		
		AssignLiquidMesh (vertices, triangles, uv);
	}

	void AssignLiquidMesh(ArrayList vertices, ArrayList triangles, ArrayList uv) {
		// Build the Mesh:
		Mesh mesh = new Mesh ();
		liquid_mf.mesh = mesh;

		// Convert the arrays into more compatible formats
		Vector3[] vertsBuiltin = (Vector3[])vertices.ToArray (typeof(Vector3));
		int[] trianglesBuiltin = (int[])triangles.ToArray (typeof(int));
		Vector2[] uvBuiltin = (Vector2[])uv.ToArray (typeof(Vector2));
		
		mesh.vertices = vertsBuiltin;
		mesh.triangles = trianglesBuiltin;
		mesh.uv = uvBuiltin;
		mesh.RecalculateNormals();
		mesh.Optimize ();
	}

	public void Degenerate() { // This mesh must disappear
		Mesh mesh = new Mesh ();
		liquid_mf.mesh = mesh;
		land_mf.mesh = mesh;
		land_mc.sharedMesh = mesh;
		gameObject.SetActive(false);
		generated = false;
	}
}
