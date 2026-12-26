using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class GridWithWallsGenerators : MonoBehaviour
{
    [Header("Grid Settings")]
    public int width = 20;
    public int height = 20;
    public float tileSpacing = 1f;
    public float wallThickness = 0.1f;
    public float tileHeight = 0.2f;

    public Action OnMazeGenerated;

    private Material tileMaterial;
    private Material wallMaterial;

    private GameObject[,] tiles;

    [HideInInspector] public Dictionary<Vector2Int, GameObject> verticalWalls = new();
    [HideInInspector] public Dictionary<Vector2Int, GameObject> horizontalWalls = new();

    private void Start()
    {
        CreateMaterials();
        GenerateTiles();
        GenerateAllWalls();
        GenerateOuterWalls();
        StartCoroutine(GenerateMazeDFS(new Vector2Int(0, 0)));
    }

    void CreateMaterials()
    {
        string shaderName = "Standard";
        if (GraphicsSettings.currentRenderPipeline != null)
            shaderName = "Universal Render Pipeline/Lit";

        Shader shader = Shader.Find(shaderName);
        if (!shader)
        {
            Debug.LogError("Shader not found.");
            return;
        }

        tileMaterial = new Material(shader) { color = Color.gray };
        wallMaterial = new Material(shader) { color = Color.black };
    }

    void GenerateTiles()
    {
        tiles = new GameObject[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 tilePos = new Vector3(x * tileSpacing, 0, z * tileSpacing);
                GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tile.transform.position = tilePos;
                tile.transform.localScale = new Vector3(1f, tileHeight, 1f);
                tile.transform.parent = transform;
                tile.name = $"Tile_{x}_{z}";

                Renderer rend = tile.GetComponent<Renderer>();

                if (x == 0 && z == 0)
                {
                    rend.material = new Material(tileMaterial);
                    rend.material.color = Color.cyan;
                    tile.name += "_Start";
                }
                else if (x == width - 1 && z == height - 1)
                {
                    rend.material = new Material(tileMaterial);
                    rend.material.color = Color.magenta;
                    tile.name += "_Goal";
                }
                else
                {
                    rend.material = tileMaterial;
                }

                tiles[x, z] = tile;
            }
        }
    }

    void GenerateAllWalls()
    {
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 basePos = tiles[x, z].transform.position;

                // Right wall
                if (x < width - 1)
                {
                    Vector3 vWallPos = basePos + new Vector3(0.5f, tileHeight / 2, 0);
                    GameObject vWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    vWall.transform.position = vWallPos;
                    vWall.transform.localScale = new Vector3(wallThickness, tileHeight + 0.1f, 1f);
                    vWall.transform.parent = transform;
                    vWall.name = $"WallV_{x}_{z}";
                    vWall.GetComponent<Renderer>().material = wallMaterial;
                    verticalWalls[new Vector2Int(x, z)] = vWall;
                }

                // Top wall
                if (z < height - 1)
                {
                    Vector3 hWallPos = basePos + new Vector3(0, tileHeight / 2, 0.5f);
                    GameObject hWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    hWall.transform.position = hWallPos;
                    hWall.transform.localScale = new Vector3(1f, tileHeight + 0.1f, wallThickness);
                    hWall.transform.parent = transform;
                    hWall.name = $"WallH_{x}_{z}";
                    hWall.GetComponent<Renderer>().material = wallMaterial;
                    horizontalWalls[new Vector2Int(x, z)] = hWall;
                }
            }
        }
    }

    void GenerateOuterWalls()
    {
        float heightY = tileHeight + 0.1f;

        for (int z = 0; z < height; z++)
        {
            Vector3 pos = new Vector3(-0.5f, tileHeight / 2, z * tileSpacing);
            CreateOuterWall(pos, new Vector3(wallThickness, heightY, 1f));
        }

        for (int x = 0; x < width; x++)
        {
            Vector3 pos = new Vector3(x * tileSpacing, tileHeight / 2, -0.5f);
            CreateOuterWall(pos, new Vector3(1f, heightY, wallThickness));
        }

        for (int z = 0; z < height; z++)
        {
            Vector3 pos = new Vector3((width - 1) * tileSpacing + 0.5f, tileHeight / 2, z * tileSpacing);
            CreateOuterWall(pos, new Vector3(wallThickness, heightY, 1f));
        }

        for (int x = 0; x < width; x++)
        {
            Vector3 pos = new Vector3(x * tileSpacing, tileHeight / 2, (height - 1) * tileSpacing + 0.5f);
            CreateOuterWall(pos, new Vector3(1f, heightY, wallThickness));
        }
    }

    void CreateOuterWall(Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.transform.parent = this.transform;
        wall.GetComponent<Renderer>().material = wallMaterial;
    }

    IEnumerator GenerateMazeDFS(Vector2Int start)
    {
        yield return new WaitForSeconds(1f); // Allow scene setup

        Stack<Vector2Int> stack = new();
        HashSet<Vector2Int> visited = new();
        stack.Push(start);
        visited.Add(start);

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Pop();
            List<Vector2Int> neighbors = GetUnvisitedNeighbors(current, visited);

            if (neighbors.Count > 0)
            {
                stack.Push(current);

                Vector2Int next = neighbors[UnityEngine.Random.Range(0, neighbors.Count)];
                visited.Add(next);
                RemoveWallBetween(current, next);
                stack.Push(next);

                yield return new WaitForSeconds(0.01f);
            }
        }

        Debug.Log("Maze generation complete — path from Start to Goal guaranteed!");

        // ✅ Invoke event after maze is complete
        OnMazeGenerated?.Invoke();
    }

    List<Vector2Int> GetUnvisitedNeighbors(Vector2Int cell, HashSet<Vector2Int> visited)
    {
        List<Vector2Int> neighbors = new();
        Vector2Int[] directions = {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        foreach (var dir in directions)
        {
            Vector2Int neighbor = cell + dir;
            if (neighbor.x >= 0 && neighbor.x < width &&
                neighbor.y >= 0 && neighbor.y < height &&
                !visited.Contains(neighbor))
            {
                neighbors.Add(neighbor);
            }
        }

        return neighbors;
    }

    void RemoveWallBetween(Vector2Int a, Vector2Int b)
    {
        Vector2Int dir = b - a;

        if (dir == Vector2Int.right && verticalWalls.TryGetValue(a, out GameObject wallR))
            Destroy(wallR);
        else if (dir == Vector2Int.left && verticalWalls.TryGetValue(b, out GameObject wallL))
            Destroy(wallL);
        else if (dir == Vector2Int.up && horizontalWalls.TryGetValue(a, out GameObject wallT))
            Destroy(wallT);
        else if (dir == Vector2Int.down && horizontalWalls.TryGetValue(b, out GameObject wallB))
            Destroy(wallB);
    }
}