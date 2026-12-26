using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MazeSolver : MonoBehaviour
{
    [Header("Solver Settings")]
    public GridWithWallsGenerators gridGenerator;
    public float pathTraceDelay = 0.02f;

    private Vector2Int startCoord = new Vector2Int(0, 0);
    private Vector2Int goalCoord;

    private void Start()
    {
        goalCoord = new Vector2Int(gridGenerator.width - 1, gridGenerator.height - 1);

        // Subscribe to maze generation complete event
        gridGenerator.OnMazeGenerated += () => StartCoroutine(SolveMazeBFS());
    }

    IEnumerator SolveMazeBFS()
    {
        yield return new WaitForSeconds(0.1f); // Short delay to ensure walls are finalized

        Queue<Vector2Int> queue = new();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new();
        HashSet<Vector2Int> visited = new();

        queue.Enqueue(startCoord);
        visited.Add(startCoord);
        cameFrom[startCoord] = startCoord;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            if (current == goalCoord)
                break;

            foreach (var dir in GetOpenDirections(current))
            {
                Vector2Int neighbor = current + dir;
                if (!visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    cameFrom[neighbor] = current;
                    queue.Enqueue(neighbor);
                }
            }
        }

        if (!cameFrom.ContainsKey(goalCoord))
        {
            Debug.LogError("No path found!");
            yield break;
        }

        // Reconstruct path
        List<Vector2Int> path = new();
        Vector2Int step = goalCoord;

        while (step != startCoord)
        {
            path.Add(step);
            step = cameFrom[step];
        }

        path.Add(startCoord);
        path.Reverse();

        // Draw red markers along the path
        foreach (var pos in path)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.transform.position = new Vector3(pos.x * gridGenerator.tileSpacing, gridGenerator.tileHeight + 0.01f, pos.y * gridGenerator.tileSpacing);
            marker.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
            marker.GetComponent<Renderer>().material.color = Color.red;
            Destroy(marker.GetComponent<Collider>());
            yield return new WaitForSeconds(pathTraceDelay);
        }

        Debug.Log("Maze solved!");
    }

    List<Vector2Int> GetOpenDirections(Vector2Int current)
    {
        List<Vector2Int> directions = new();
        Vector2Int[] cardinal = {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        foreach (var dir in cardinal)
        {
            Vector2Int neighbor = current + dir;

            if (neighbor.x < 0 || neighbor.x >= gridGenerator.width ||
                neighbor.y < 0 || neighbor.y >= gridGenerator.height)
                continue;

            // Check if wall between current and neighbor is missing (destroyed)
            if (dir == Vector2Int.right && !gridGenerator.verticalWalls.ContainsKey(current))
                directions.Add(dir);
            else if (dir == Vector2Int.left && !gridGenerator.verticalWalls.ContainsKey(neighbor))
                directions.Add(dir);
            else if (dir == Vector2Int.up && !gridGenerator.horizontalWalls.ContainsKey(current))
                directions.Add(dir);
            else if (dir == Vector2Int.down && !gridGenerator.horizontalWalls.ContainsKey(neighbor))
                directions.Add(dir);
        }

        return directions;
    }
}