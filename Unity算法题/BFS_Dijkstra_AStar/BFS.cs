using System;
using System.Collections.Generic;

namespace PathfindingExamples.Bfs
{
    public struct Point : IEquatable<Point>
    {
        public readonly int X;
        public readonly int Y;

        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(Point other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is Point && Equals((Point)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Y;
            }
        }

        public override string ToString()
        {
            return "(" + X + "," + Y + ")";
        }
    }

    public static class BfsDemo
    {
        private static readonly int[,] Directions =
        {
            { 1, 0 },
            { -1, 0 },
            { 0, 1 },
            { 0, -1 }
        };

        // BFS 把所有可行走格子的移动成本都视为 1，因此得到最少步数路径。
        public static List<Point> FindPath(int[,] grid, Point start, Point goal)
        {
            int rows = grid.GetLength(0);
            int columns = grid.GetLength(1);

            if (!IsWalkable(grid, start) || !IsWalkable(grid, goal))
                return new List<Point>();

            Queue<Point> open = new Queue<Point>();
            bool[,] visited = new bool[rows, columns];
            Point[,] parent = new Point[rows, columns];
            bool[,] hasParent = new bool[rows, columns];

            open.Enqueue(start);
            visited[start.Y, start.X] = true;

            while (open.Count > 0)
            {
                Point current = open.Dequeue();

                if (current.Equals(goal))
                    return ReconstructPath(parent, hasParent, start, goal);

                for (int i = 0; i < Directions.GetLength(0); i++)
                {
                    Point next = new Point(
                        current.X + Directions[i, 0],
                        current.Y + Directions[i, 1]
                    );

                    if (!IsWalkable(grid, next))
                        continue;

                    if (visited[next.Y, next.X])
                        continue;

                    visited[next.Y, next.X] = true;
                    parent[next.Y, next.X] = current;
                    hasParent[next.Y, next.X] = true;
                    open.Enqueue(next);
                }
            }

            return new List<Point>();
        }

        private static bool IsWalkable(int[,] grid, Point point)
        {
            int rows = grid.GetLength(0);
            int columns = grid.GetLength(1);

            return point.X >= 0 && point.X < columns
                && point.Y >= 0 && point.Y < rows
                && grid[point.Y, point.X] > 0;
        }

        private static List<Point> ReconstructPath(
            Point[,] parent,
            bool[,] hasParent,
            Point start,
            Point goal)
        {
            List<Point> path = new List<Point>();
            Point current = goal;
            path.Add(current);

            while (!current.Equals(start))
            {
                if (!hasParent[current.Y, current.X])
                    return new List<Point>();

                current = parent[current.Y, current.X];
                path.Add(current);
            }

            path.Reverse();
            return path;
        }

        private static void PrintPath(List<Point> path)
        {
            if (path.Count == 0)
            {
                Console.WriteLine("找不到路径");
                return;
            }

            Console.WriteLine("BFS 最少步数: " + (path.Count - 1));
            Console.WriteLine(string.Join(" -> ", path));
        }

        public static void Main()
        {
            int[,] grid =
            {
                { 1, 1, 1, 1, 1, 1, 1 },
                { 1, 0, 0, 0, 0, 0, 1 },
                { 1, 9, 9, 9, 9, 9, 1 },
                { 1, 1, 1, 1, 1, 1, 1 },
                { 1, 1, 1, 1, 1, 1, 1 }
            };

            Point start = new Point(0, 2);
            Point goal = new Point(6, 2);

            PrintPath(FindPath(grid, start, goal));
        }
    }
}
