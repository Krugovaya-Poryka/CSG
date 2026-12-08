using System.Collections.Generic;
using UnityEngine;

public static class HexPathfinding
{
    public static List<Vector2Int> GetNeighbors(Vector2Int hex)
    {
        List<Vector2Int> neighbors = new List<Vector2Int>();
        bool isEvenRow = hex.y % 2 == 0;

        int[,] offsets = isEvenRow ? new int[,] {
            { -1,  0 }, { +1,  0 },
            { -1, +1 }, {  0, +1 },
            { -1, -1 }, {  0, -1 }
        } : new int[,] {
            { -1,  0 }, { +1,  0 },
            {  0, +1 }, { +1, +1 },
            {  0, -1 }, { +1, -1 }
        };

        for (int i = 0; i < 6; i++)
        {
            neighbors.Add(new Vector2Int(hex.x + offsets[i, 0], hex.y + offsets[i, 1]));
        }

        return neighbors;
    }

    public static Dictionary<Vector2Int, Vector2Int> FindReachableArea(
        Vector2Int start,
        int speed,
        bool isFlyer,
        HashSet<Vector2Int> blockedHexes,
        int columns,
        int rows)
    {
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        cameFrom[start] = start;

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        frontier.Enqueue(start);

        var costSoFar = new Dictionary<Vector2Int, int>();
        costSoFar[start] = 0;

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();

            if (costSoFar[current] >= speed) continue;

            foreach (Vector2Int next in GetNeighbors(current))
            {
                // Не виходимо за межі поля бою
                if (next.x < 0 || next.x >= columns || next.y < 0 || next.y >= rows) continue;

                // Наземні юніти не можуть проходити крізь перешкоди/юнітів.
                // Літаючі юніти ігнорують перешкоди під час переміщення.
                if (!isFlyer && blockedHexes.Contains(next)) continue;

                int newCost = costSoFar[current] + 1;
                if (!costSoFar.ContainsKey(next) || newCost < costSoFar[next])
                {
                    costSoFar[next] = newCost;
                    frontier.Enqueue(next);
                    cameFrom[next] = current;
                }
            }
        }

        return cameFrom;
    }

    public static List<Vector2Int> ReconstructPath(
        Vector2Int start,
        Vector2Int target,
        Dictionary<Vector2Int, Vector2Int> cameFrom,
        bool isFlyer)
    {
        List<Vector2Int> path = new List<Vector2Int>();

        if (isFlyer)
        {
            path.Add(target);
            return path;
        }

        if (cameFrom == null || !cameFrom.ContainsKey(target)) return path;

        Vector2Int current = target;
        int safetyCounter = 0; // Захист від нескінченного циклу

        while (current != start && safetyCounter < 500)
        {
            path.Add(current);

            if (!cameFrom.ContainsKey(current)) break;

            Vector2Int next = cameFrom[current];

            // Якщо застрягли на старій стартовій точці
            if (next == current) break;

            current = next;
            safetyCounter++;
        }

        path.Reverse();
        return path;
    }
}