using System;
using System.Collections.Generic;

namespace PathfindingExamples.AStar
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

    public static class AStarDemo
    {
        private struct State
        {
            public readonly Point Point;
            public readonly int G;
            public readonly int H;

            public int F
            {
                get { return G + H; }
            }

            public State(Point point, int g, int h)
            {
                Point = point;
                G = g;
                H = h;
            }
        }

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
                    if (!IsBetter(data[index], data[parent]))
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
                    int best = index;

                    if (left < data.Count && IsBetter(data[left], data[best]))
                        best = left;
                    if (right < data.Count && IsBetter(data[right], data[best]))
                        best = right;
                    if (best == index)
                        break;

                    Swap(index, best);
                    index = best;
                }

                return result;
            }

            private static bool IsBetter(State a, State b)
            {
                if (a.F != b.F)
                    return a.F < b.F;

                // F 相同时优先选择更靠近终点的节点。
                return a.H < b.H;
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

        // 使用曼哈顿距离 × 最小移动成本作为 H，不会高估四方向网格的真实成本。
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

            int minimumStepCost = FindMinimumStepCost(grid);
            int[,] gScore = new int[rows, columns];
            Point[,] parent = new Point[rows, columns];
            bool[,] hasParent = new bool[rows, columns];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                    gScore[y, x] = int.MaxValue;
            }

            MinHeap open = new MinHeap();
            gScore[start.Y, start.X] = 0;
            open.Push(new State(
                start,
                0,
                Heuristic(start, goal, minimumStepCost)
            ));

            while (open.Count > 0)
            {
                State current = open.Pop();

                // 跳过堆中已经过期的旧记录。
                if (current.G != gScore[current.Point.Y, current.Point.X])
                    continue;

                // 终点作为当前最优节点出堆时，路径才确定为最优。
                if (current.Point.Equals(goal))
                {
                    totalCost = current.G;
                    return ReconstructPath(parent, hasParent, start, goal);
                }

                for (int i = 0; i < Directions.GetLength(0); i++)
                {
                    Point next = new Point(
                        current.Point.X + Directions[i, 0],
                        current.Point.Y + Directions[i, 1]
                    );

                    if (!IsWalkable(grid, next))
                        continue;

                    int tentativeG = current.G + grid[next.Y, next.X];

                    if (tentativeG >= gScore[next.Y, next.X])
                        continue;

                    gScore[next.Y, next.X] = tentativeG;
                    parent[next.Y, next.X] = current.Point;
                    hasParent[next.Y, next.X] = true;

                    int h = Heuristic(next, goal, minimumStepCost);
                    open.Push(new State(next, tentativeG, h));
                }
            }

            return new List<Point>();
        }

        private static int Heuristic(Point current, Point goal, int minimumStepCost)
        {
            int manhattan = Math.Abs(current.X - goal.X)
                          + Math.Abs(current.Y - goal.Y);
            return manhattan * minimumStepCost;
        }

        private static int FindMinimumStepCost(int[,] grid)
        {
            int minimum = int.MaxValue;

            for (int y = 0; y < grid.GetLength(0); y++)
            {
                for (int x = 0; x < grid.GetLength(1); x++)
                {
                    int value = grid[y, x];
                    if (value > 0 && value < minimum)
                        minimum = value;
                }
            }

            return minimum;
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

            Console.WriteLine("A* 最低总代价: " + totalCost);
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
