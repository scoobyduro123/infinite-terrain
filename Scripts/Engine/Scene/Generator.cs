using System;
using System.Collections;
using UnityEngine;

public class Generator : MonoBehaviour
{
    public enum TerrainType
    {
        Hills,
        Flat
    }

    [Serializable]
    public class TreeProperties
    {
        public bool spawnTrees = true;
        public int radius = 4;
        public int height = 6;
        public int spawnChance = 2;
    }

    [Serializable]
    public class TerrainTexture
    {
        public string name;
        [HideInInspector]
        public Vector2 position; // Don't worry, you don't have to set this :)
        public Texture2D texture;
    }

    [Serializable]
    public class Bounds
    {
        public Transform north;
        public Transform south;
        public Transform east;
        public Transform west;
    }

    public TerrainType terrainType = TerrainType.Hills;
    public Vector3 worldSize = new Vector3(256f, 64f, 256f);
    private int[] worldData; // Block data. Stored in a single dimension
    private float seed;
    public Chunk worldChunkPrefab;
    public Vector3 chunkBlockAmount = new Vector3(16f, 64f, 16f);
    [HideInInspector]
    public Vector3 chunkAmount = new Vector3(16f, 4f, 16f);
    public int viewRadius = 4; // Radius of chunks we must render ahead the player
    public bool generateOnStart = true;
    public Bounds worldBounds;

    private ArrayList chunkGenQueue = new ArrayList(1);
    public Chunk[,,] chunkArray;
    private bool loading = true;
    public LoadingScreen loadingScreen;

    public TreeProperties treeProperties;
    public Transform playerObj;
    private Vector3 centerPosition;

    public TerrainTexture[] textures = new TerrainTexture[1];
    public Material mat_terrain;
    public Texture tex_terrain;
    public int tex_resolution = 32; // Resolution of each individual texture
    private int tex_squareRootRes = 1; // 4 X 4 = 16 textures

    private float lastChunkCheck = -10f;
    private float lastChunkUpdate = -10f;

    private Vector3 curChunkPos;

    private int startingChunksToLoad;

    private void Awake()
    {
        loadingScreen.text.text = "Generating World";
        centerPosition = new Vector3((int)worldSize.x / 2, (int)worldSize.y, (int)worldSize.z / 2);

        // We musn't fall off the world!
        worldBounds.north.position = new Vector3((int)worldSize.x / 2, (int)worldSize.y / 2, (int)worldSize.z - 0.5f);
        worldBounds.south.position = new Vector3((int)worldSize.x / 2, (int)worldSize.y / 2, -0.5f);
        worldBounds.east.position = new Vector3(-0.5f, (int)worldSize.y / 2, (int)worldSize.z / 2);
        worldBounds.west.position = new Vector3((int)worldSize.x - 0.5f, (int)worldSize.y / 2, (int)worldSize.z / 2);
        worldBounds.north.GetComponent<BoxCollider>().size = new Vector3((int)worldSize.x, (int)worldSize.y * 2, 1);
        worldBounds.south.GetComponent<BoxCollider>().size = new Vector3((int)worldSize.x, (int)worldSize.y * 2, 1);
        worldBounds.east.GetComponent<BoxCollider>().size = new Vector3(1, (int)worldSize.y * 2, (int)worldSize.z);
        worldBounds.west.GetComponent<BoxCollider>().size = new Vector3(1, (int)worldSize.y * 2, (int)worldSize.z);

        // Check for the terrain texture
        if (tex_terrain != null)
        {
            mat_terrain.mainTexture = tex_terrain;
        }
        if (mat_terrain.mainTexture == null)
        {
            Debug.LogWarning("Terrain texture not found. Select 'Generate Texture' under the Terrain Game Object.");
        }
    }

    /* Take all our terrain textures and combine them onto one */
    public Texture2D GenerateTexture()
    {
        tex_squareRootRes = 1;
        while (textures.Length > Mathf.Pow(tex_squareRootRes, 2))
        {
            tex_squareRootRes = tex_squareRootRes * 2; // Expand the texture size to make room for enough textures
        }

        tex_terrain = null;
        Vector2 tex_size = new Vector2(tex_squareRootRes, tex_squareRootRes);
        Texture2D texture2D = new Texture2D(tex_resolution * (int)tex_size.x, tex_resolution * (int)tex_size.y); // Set up our new texture
        int i = 0;
        for (int x = 0; x < (int)tex_size.x; x++)
        {
            for (int y = 0; y < (int)tex_size.y; y++)
            {
                if (i < textures.Length)
                {
                    Color[] pixels = textures[i].texture.GetPixels(0, 0, tex_resolution, tex_resolution);
                    texture2D.SetPixels(x * tex_resolution, y * tex_resolution, tex_resolution, tex_resolution, pixels);
                    textures[i].position = new Vector2(x, y);
                    i++;
                }
                else
                {
                    break;
                }
            }
        }
        texture2D.Apply();
        worldChunkPrefab.textureSize = tex_squareRootRes;
        return texture2D;
    }

    public void ApplyTexture()
    {
        tex_terrain = Resources.Load("TerrainTexture") as Texture;
        mat_terrain.mainTexture = tex_terrain;
    }

    private void Start()
    {
        if (generateOnStart)
        {
            GenerateWorld(false);
        }
    }

    public void GenerateWorld(bool inEditor)
    {
        // Set up some variables
        chunkAmount = new Vector3(worldSize.x / chunkBlockAmount.x, worldSize.y / chunkBlockAmount.y, worldSize.z / chunkBlockAmount.z);
        worldData = new int[Mathf.RoundToInt(worldSize.x * worldSize.y * worldSize.z)];
        centerPosition = new Vector3(worldSize.x / 2f, worldSize.y / 2f, worldSize.z / 2f);
        chunkArray = new Chunk[(int)chunkAmount.x, (int)chunkAmount.y, (int)chunkAmount.z];

        loading = true;
        if (terrainType == TerrainType.Hills)
        {
            seed = UnityEngine.Random.Range(1f, 6f) / 1000f; // Lets have a bit of randomness
            for (int x = 0; x < worldSize.x; x++)
            {

                for (int y = 0; y < worldSize.y - 1f; y++)
                {

                    for (int z = 0; z < worldSize.z; z++)
                    {
                        if (y < Perlin(new Vector3(x, y, z)) / 1.5)
                        {
                            if (y < 8)
                            {
                                UpdateBlock(new Vector3(x, y, z), 7, true); // Sand
                            }
                            else
                            {
                                if ((y + 1) < Perlin(new Vector3(x, (y + 1), z)) / 1.5)
                                {
                                    UpdateBlock(new Vector3(x, y, z), 3, true); // Dirt
                                }
                                else
                                {
                                    UpdateBlock(new Vector3(x, y, z), 1, true); // Grass
                                }
                                if ((y + 1) < (double)Perlin(new Vector3(x, (y + 1), z)) / 1.5 && (y + 2) < Perlin(new Vector3(x, (y + 2), z)) / 1.5 && (y + 3) < Perlin(new Vector3(x, (y + 3), z)) / 1.5)
                                {
                                    UpdateBlock(new Vector3(x, y, z), 2, true); // Stone
                                }
                            }
                        }
                        if (y == 0)
                        {
                            UpdateBlock(new Vector3(x, y, z), 7, true); // Sand sea floor
                        }
                    }
                }
            }
        }

        if (terrainType == TerrainType.Flat)
        {   // Generate a flat world
            for (int x_flat = 0; x_flat < worldSize.x; x_flat++)
            {
                for (int y_flat = 0; y_flat < worldSize.y; y_flat++)
                {
                    for (int z_flat = 0; z_flat < worldSize.z; z_flat++)
                    {
                        if (y_flat < 8 && y_flat > 5)
                        {
                            UpdateBlock(new Vector3((int)x_flat, (int)y_flat, (int)z_flat), 3, true); // Dirt
                        }
                        if (y_flat <= 5)
                        {
                            UpdateBlock(new Vector3((int)x_flat, (int)y_flat, (int)z_flat), 2, true); // Stone
                        }
                        if (y_flat == 8)
                        {
                            UpdateBlock(new Vector3((int)x_flat, (int)y_flat, (int)z_flat), 1, true); // Grass
                        }
                    }
                }
            }
        }

        /* Generate oceans. Must be done outside of land creation in order to not overwrite it*/
        for (int x2 = 0; x2 < worldSize.x; x2++)
        {

            for (int y2 = 0; y2 < worldSize.y; y2++)
            {

                for (int z2 = 0; z2 < worldSize.z; z2++)
                {
                    if (y2 < 7 && GetBlock(new Vector3(x2, y2, z2)) == 0)
                    {
                        UpdateBlock(new Vector3(x2, y2, z2), 18, true); // Sea
                    }

                    if (y2 > 11 && UnityEngine.Random.Range(0, 1000) > 998 && GetBlock(new Vector3(x2, y2 + 1, z2)) > 0
                        && GetBlock(new Vector3(x2, y2 - 1, z2)) > 0 && (GetBlock(new Vector3(x2 + 1, y2, z2)) == 0
                            || GetBlock(new Vector3(x2 - 1, y2, z2)) == 0 || GetBlock(new Vector3(x2, y2, z2 + 1)) == 0
                            || GetBlock(new Vector3(x2, y2, z2 - 1)) == 0))
                    { // To create a waterfall, we must place a water voxel in the side of a cliff face
                        UpdateBlock(new Vector3(x2, y2, z2), 18, true); // Waterfall
                    }
                }
            }
        }

        /* Random tree placement */
        if (treeProperties.spawnTrees)
        {
            for (int x3 = 0; x3 < worldSize.x; x3++)
            {
                for (int z3 = 0; z3 < worldSize.z; z3++)
                {
                    if (UnityEngine.Random.Range(1, 1000) > 1000 - treeProperties.spawnChance)
                    {
                        int y3 = -1;
                        for (int i = (int)(worldSize.y - 1f); i > 10; i--)
                        { // Detect land surface from the sky
                            if (GetBlock(new Vector3(x3, i, z3)) == 1)
                            {
                                y3 = i + 1;
                                break;
                            }
                        }
                        if (y3 > -1)
                        {
                            PlantTree(x3, y3, z3);
                        }
                    }
                }
            }
        }

        /* Create world chunks*/
        int chunkIndex = 0;
        for (int x4 = 0; x4 < chunkAmount.x; x4++)
        {

            for (int y4 = 0; y4 < chunkAmount.y; y4++)
            {

                for (int z4 = 0; z4 < chunkAmount.z; z4++)
                {
                    Chunk chunk = (Chunk)UnityEngine.Object.Instantiate(worldChunkPrefab, new Vector3(x4 * chunkBlockAmount.x * worldChunkPrefab.transform.localScale.x, y4 * chunkBlockAmount.y * worldChunkPrefab.transform.localScale.y, z4 * chunkBlockAmount.z * worldChunkPrefab.transform.localScale.z), Quaternion.identity);
                    chunkArray[x4, y4, z4] = chunk;
                    chunk.gameObject.name = x4 + " " + y4 + " " + z4 + " " + chunkIndex;
                    chunk.generator = this;
                    chunk.blockSize = chunkBlockAmount;
                    chunk.position = new Vector3(x4, y4, z4);
                    chunk.playerObj = playerObj;

                    if (inEditor)
                    { // This method has been called from the editor /* Not currently used! */
                        chunk.gameObject.SetActive(true);
                        chunk.BuildLandMesh();
                        chunk.BuildLiquidMesh();
                        chunk.generated = true;
                        chunk.OnInstantiate();
                    }
                    chunkIndex++;
                }
            }
        }
    }

    public ArrayList TestPlayerPosition(Vector3 pos, Vector3 size)
    {
        // Obtain the blocks that our player is covering

        Vector3 roundedPosition;
        Vector3 roundedSize;
        roundedPosition = new Vector3(Mathf.RoundToInt((float)pos.x) - ((float)size.x / 2), Mathf.RoundToInt((float)pos.y) - 0.5f, Mathf.RoundToInt((float)pos.z) - ((float)size.z / 2)); // Convert our player position to something our world data could understand
        roundedSize = new Vector3(Mathf.RoundToInt((float)size.x), Mathf.RoundToInt((float)size.y), Mathf.RoundToInt((float)size.z));
        ArrayList positions = new ArrayList(1);

        for (int x = 0; x < (int)roundedSize.x + 1; x++)
        {
            for (int y = 0; y < (int)roundedSize.y + 1; y++)
            {
                for (int z = 0; z < (int)roundedSize.z + 1; z++)
                {
                    positions.Add(new Vector3(roundedPosition.x + x, roundedPosition.y + y, roundedPosition.z + z));
                }
            }
        }
        return positions;
    }

    public bool PlayerBouyancy(Vector3 pos, Vector3 size)
    {
        // Obtain the blocks that our player is covering

        Vector3 roundedPosition;
        Vector3 roundedSize;
        roundedPosition = new Vector3(Mathf.RoundToInt((float)pos.x) - ((float)size.x / 2), Mathf.RoundToInt((float)pos.y) - 0.5f, Mathf.RoundToInt((float)pos.z) - ((float)size.z / 2)); // Convert our player position to something our world data could understand
        roundedSize = new Vector3(Mathf.RoundToInt((float)size.x), Mathf.RoundToInt((float)size.y), Mathf.RoundToInt((float)size.z));

        for (int x = 0; x < (int)roundedSize.x; x++)
        {
            for (int y = 0; y < (int)roundedSize.y; y++)
            {
                for (int z = 0; z < (int)roundedSize.z; z++)
                {
                    if (GetBlock(new Vector3((int)roundedPosition.x + x, (int)roundedPosition.y + y, (int)roundedPosition.z + z)) >= 11 && GetBlock(new Vector3((int)roundedPosition.x + x, (int)roundedPosition.y + y, (int)roundedPosition.z + z)) <= 20)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
        }
        return false; // If all else fails...
    }

    public bool CameraWater(Vector3 pos)
    { // Check if the camera is in water
        Vector3 roundedPosition;
        roundedPosition = new Vector3(Mathf.RoundToInt((float)pos.x), Mathf.RoundToInt((float)pos.y), Mathf.RoundToInt((float)pos.z));

        if (GetBlock(new Vector3((int)roundedPosition.x, (int)roundedPosition.y, (int)roundedPosition.z)) >= 11 && GetBlock(new Vector3((int)roundedPosition.x, (int)roundedPosition.y, (int)roundedPosition.z)) <= 20)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public int GetBlock(Vector3 pos)
    {
        if (pos.x < worldSize.x && pos.x >= 0 && pos.y < worldSize.y && pos.y >= 0 && pos.z < worldSize.z && pos.z >= 0)
        {
            return worldData[Mathf.RoundToInt(pos.x + worldSize.x * pos.y + worldSize.x * worldSize.y * pos.z)];
        }
        else
        {
            return -1; // Return an invalid number if the coordinates given are outside our world
        }
    }

    public void UpdateBlock(Vector3 pos, int blockIndex, bool creation)
    {
        if (creation)
        {
            if (pos.x < worldSize.x && pos.x >= 0 && pos.y < worldSize.y && pos.y >= 0 && pos.z < worldSize.z && pos.z >= 0)
            { // We can now edit the sea floor
                worldData[Mathf.RoundToInt(pos.x + worldSize.x * pos.y + worldSize.x * worldSize.y * pos.z)] = blockIndex;
            }
        }
        else
        {
            if (pos.x < worldSize.x && pos.x >= 0 && pos.y < worldSize.y && pos.y >= 1 && pos.z < worldSize.z && pos.z >= 0)
            { // Do not allow the sea floor to be destroyed
                worldData[Mathf.RoundToInt(pos.x + worldSize.x * pos.y + worldSize.x * worldSize.y * pos.z)] = blockIndex;
            }
        }
    }

    public void UpdateChunkLandMesh(Vector3 pos)
    { // Called by our chunk script
        if ((int)pos.x < (int)chunkAmount.x && (int)pos.x >= 0 && (int)pos.y < (int)chunkAmount.y && (int)pos.y >= 0 && (int)pos.z < (int)chunkAmount.z && (int)pos.z >= 0)
        {
            (chunkArray[(int)pos.x, (int)pos.y, (int)pos.z] as Chunk).BuildLandMesh();
        }
    }

    public void UpdateChunkLiquidMesh(Vector3 pos)
    { // Called by our chunk script
        if ((int)pos.x < (int)chunkAmount.x && (int)pos.x >= 0 && (int)pos.y < (int)chunkAmount.y && (int)pos.y >= 0 && (int)pos.z < (int)chunkAmount.z && (int)pos.z >= 0)
        {
            (chunkArray[(int)pos.x, (int)pos.y, (int)pos.z] as Chunk).BuildLiquidMesh();
        }
    }

    private void Update()
    {
        if (Time.time > lastChunkCheck + 0.1f)
        {
            loadingScreen.text.text = "Generating Chunks";
            for (int x = 0; x < chunkAmount.x; x++)
            {

                for (int y = 0; y < chunkAmount.y; y++)
                {

                    for (int z = 0; z < chunkAmount.z; z++)
                    {

                        curChunkPos = (chunkArray[x, y, z] as Chunk).myTransform.position;
                        if (Vector3.Distance(new Vector3(curChunkPos.x + (float)((int)chunkBlockAmount.x / 2), curChunkPos.y + (float)((int)chunkBlockAmount.y / 2), curChunkPos.z + (float)((int)chunkBlockAmount.z / 2)), centerPosition) < (float)viewRadius * (float)chunkBlockAmount.x)
                        {
                            if (!(chunkArray[x, y, z] as Chunk).generated)
                            {
                                chunkGenQueue.Add(chunkArray[x, y, z] as Chunk); // This chunk is within view distance, add it to the queue
                                (chunkArray[x, y, z] as Chunk).generated = true;
                            }
                        }
                        else
                        {
                            (chunkArray[x, y, z] as Chunk).Degenerate();
                        }
                    }
                }
            }
            if (loading && startingChunksToLoad == 0)
            {
                startingChunksToLoad = chunkGenQueue.Count - 1;
            }
            lastChunkCheck = Time.time;
        }
        if (Time.time > lastChunkUpdate + 0.02f)
        {
            if (chunkGenQueue.Count > 0)
            {
                (chunkGenQueue[0] as Chunk).gameObject.SetActive(true);
                (chunkGenQueue[0] as Chunk).BuildLandMesh();
                (chunkGenQueue[0] as Chunk).BuildLiquidMesh();
                (chunkGenQueue[0] as Chunk).generated = true;
                chunkGenQueue.RemoveAt(0); // Remove this chunk from the queue, we have loaded it
            }
            else
            {
                loading = false;
            }
            lastChunkUpdate = Time.time;
        }
        if (loading)
        {
            centerPosition = new Vector3(worldSize.x / 2f, worldSize.y / 2f, worldSize.z / 2f);
            loadingScreen.curProgress = 1f - ((float)chunkGenQueue.Count - 1f) / (float)startingChunksToLoad; // Update the progress bar
        }
        else
        {
            centerPosition = playerObj.position;
        }
        if (Time.frameCount % 30 == 0)
        {
            System.GC.Collect();
        }
    }

    private void PlantTree(int x2, int y2, int z2)
    {
        for (int i = x2 - treeProperties.radius; i <= x2 + treeProperties.radius; i++)
        {
            for (int j = y2 + (treeProperties.height + 3) - treeProperties.radius; j <= y2 + (treeProperties.height + 3) + treeProperties.radius; j++)
            {
                for (int k = z2 - treeProperties.radius; k <= z2 + treeProperties.radius; k++)
                {
                    if (Vector3.Distance(new Vector3((float)x2, (float)(y2 + (treeProperties.height + 3)), (float)z2), new Vector3((float)i, (float)j, (float)k)) <= (float)treeProperties.radius && i >= 0 && (float)i <= worldSize.x - 1f && j >= 0 && (float)j <= worldSize.y - 1f && k >= 0 && (float)k <= worldSize.z - 1f)
                    {
                        UpdateBlock(new Vector3((float)i, (float)j, (float)k), 4, true);
                    }
                }
            }
        }
        for (int l = 0; l <= treeProperties.height * 2; l++)
        {
            UpdateBlock(new Vector3((float)x2, (float)(y2 + l), (float)z2), 5, true);
        }
    }

    private float Perlin(Vector3 pos)
    {
        float num = PerlinSimplexNoise.noise(pos.x * seed, pos.y * seed, pos.z * seed) * 64f;
        float num2 = num + PerlinSimplexNoise.noise(pos.x * 0.03f, pos.y * 0.05f, pos.z * 0.03f) * 16f;
        return num2 + PerlinSimplexNoise.noise(pos.x * 0.02f, pos.y * 0.02f, pos.z * 0.02f) * 2f;
    }

    private float PerlinCaves(Vector3 pos) // NOT USED
    {
        float num = PerlinSimplexNoise.noise(pos.x * seed, pos.y * seed, pos.z * seed) * 16f;
        return num + PerlinSimplexNoise.noise(pos.x * 0.03f, pos.y * 0.05f, pos.z * 0.03f) * 8f;
    }
}