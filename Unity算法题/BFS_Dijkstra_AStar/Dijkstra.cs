using System;
using System.Collections.Generic;

namespace PathfindingExamples.Dijkstra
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

    public static class DijkstraDemo
    {
        private struct State
        {
            public readonly Point Point;
            public readonly int Cost;

            public State(Point point, int cost)
            {
                Point = point;
                Cost = cost;
            }
        }

        // 为兼容常见 Unity C# 运行环境，这里不依赖 .NET 6 的 PriorityQueue。
        private sealed class MinHeap
        {
            private readonly List<State> data = new List<State>();

            public int Count
            {
                get { return data.Count; }
            }

            public void Push(State value)
            {
                data.Add(value);
                int index = data.Count - 1;

                while (index > 0)
                {
                    int parent = (index - 1) / 2;
                    if (data[parent].Cost <= data[index].Cost)
                        break;

                    Swap(parent, index);
                    index = parent;
                }
            }

            public State Pop()
            {
                State result = data[0];
                int last = data.Count - 1;
                data[0] = data[last];
                data.RemoveAt(last);

                int index = 0;
                while (true)
                {
                    int left = index * 2 + 1;
                    int right = left + 1;
                    int smallest = index;

                    if (left < data.Count && data[left].Cost < data[smallest].Cost)
                        smallest = left;
                    if (right < data.Count && data[right].Cost < data[smallest].Cost)
                        smallest = right;
                    if (smallest == index)
                        break;

                    Swap(index, smallest);
                    index = smallest;
                }

                return result;
            }

            private void Swap(int a, int b)
            {
                State temporary = data[a];
                data[a] = data[b];
                data[b] = temporary;
            }
        }

        private static readonly int[,] Directions =
        {
            { 1, 0 },
            { -1, 0 },
            { 0, 1 },
            { 0, -1 }
        };

        // 0 是障碍，正数表示进入该格子的成本。所有成本必须非负。
        public static List<Point> FindPath(
            int[,] grid,
            Point start,
            Point goal,
            out int totalCost)
        {
            totalCost = -1;

            int rows = grid.GetLength(0);
            int columns = grid.GetLength(1);

            if (!IsWalkable(grid, start) || !IsWalkable(grid, goal))
                return new List<Point>();

            int[,] distance = new int[rows, columns];
            Point[,] parent = new Point[rows, columns];
            bool[,] hasParent = new bool[rows, columns];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                    distance[y, x] = int.MaxValue;
            }

            MinHeap open = new MinHeap();
            distance[start.Y, start.X] = 0;
            open.Push(new State(start, 0));

            while (open.Count > 0)
            {
                State current = open.Pop();

                // 堆中可能保留旧记录，跳过已经不是最优值的记录。
                if (current.Cost != distance[current.Point.Y, current.Point.X])
                    continue;

                if (current.Point.Equals(goal))
                    break;

                for (int i = 0; i < Directions.GetLength(0); i++)
                {
                    Point next = new Point(
                        current.Point.X + Directions[i, 0],
                        current.Point.Y + Directions[i, 1]
                    );

                    if (!IsWalkable(grid, next))
                        continue;

                    int newCost = current.Cost + grid[next.Y, next.X];

                    if (newCost >= distance[next.Y, next.X])
                        continue;

                    distance[next.Y, next.X] = newCost;
                    parent[next.Y, next.X] = current.Point;
                    hasParent[next.Y, next.X] = true;
                    open.Push(new State(next, newCost));
                }
            }

            if (distance[goal.Y, goal.X] == int.MaxValue)
                return new List<Point>();

            totalCost = distance[goal.Y, goal.X];
            return ReconstructPath(parent, hasParent, start, goal);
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

        private static void PrintPath(List<Point> path, int totalCost)
        {
            if (path.Count == 0)
            {
                Console.WriteLine("找不到路径");
                return;
            }

            Console.WriteLine("Dijkstra 最低总代价: " + totalCost);
            Console.WriteLine("步数: " + (path.Count - 1));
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
            int totalCost;

            List<Point> path = FindPath(grid, start, goal, out totalCost);
            PrintPath(path, totalCost);
        }
    }
}
