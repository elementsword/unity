#include <algorithm>
#include <cmath>
#include <iostream>
#include <limits>
#include <queue>
#include <vector>

struct Point
{
    int x;
    int y;

    bool operator==(const Point& other) const
    {
        return x == other.x && y == other.y;
    }
};

struct State
{
    int g;
    int h;
    Point point;

    int F() const
    {
        return g + h;
    }
};

struct CompareState
{
    bool operator()(const State& a, const State& b) const
    {
        if (a.F() != b.F())
            return a.F() > b.F();

        return a.h > b.h;
    }
};

using Grid = std::vector<std::vector<int>>;

bool IsWalkable(const Grid& grid, Point point)
{
    const int rows = static_cast<int>(grid.size());
    const int columns = static_cast<int>(grid[0].size());

    return point.x >= 0 && point.x < columns
        && point.y >= 0 && point.y < rows
        && grid[point.y][point.x] > 0;
}

int FindMinimumStepCost(const Grid& grid)
{
    int minimum = std::numeric_limits<int>::max();

    for (const auto& row : grid)
    {
        for (int value : row)
        {
            if (value > 0 && value < minimum)
                minimum = value;
        }
    }

    return minimum;
}

int Heuristic(Point current, Point goal, int minimumStepCost)
{
    int manhattan = std::abs(current.x - goal.x)
                  + std::abs(current.y - goal.y);
    return manhattan * minimumStepCost;
}

std::vector<Point> ReconstructPath(
    const std::vector<std::vector<Point>>& parent,
    const std::vector<std::vector<bool>>& hasParent,
    Point start,
    Point goal)
{
    std::vector<Point> path;
    Point current = goal;
    path.push_back(current);

    while (!(current == start))
    {
        if (!hasParent[current.y][current.x])
            return {};

        current = parent[current.y][current.x];
        path.push_back(current);
    }

    std::reverse(path.begin(), path.end());
    return path;
}

// 曼哈顿距离 × 最小移动成本不会高估四方向网格的真实剩余成本。
std::vector<Point> FindPath(
    const Grid& grid,
    Point start,
    Point goal,
    int& totalCost)
{
    totalCost = -1;

    if (grid.empty() || grid[0].empty())
        return {};
    if (!IsWalkable(grid, start) || !IsWalkable(grid, goal))
        return {};

    const int rows = static_cast<int>(grid.size());
    const int columns = static_cast<int>(grid[0].size());
    const int minimumStepCost = FindMinimumStepCost(grid);
    const int directions[4][2] =
    {
        { 1, 0 },
        { -1, 0 },
        { 0, 1 },
        { 0, -1 }
    };

    std::vector<std::vector<int>> gScore(
        rows,
        std::vector<int>(columns, std::numeric_limits<int>::max())
    );
    //parent节点 数组
    std::vector<std::vector<Point>> parent(
        rows,
        std::vector<Point>(columns, Point{ -1, -1 })
    );
    //是否有parent
    std::vector<std::vector<bool>> hasParent(
        rows,
        std::vector<bool>(columns, false)
    );
    std::priority_queue<State, std::vector<State>, CompareState> open;

    gScore[start.y][start.x] = 0;
    open.push(State
    {
        0,
        Heuristic(start, goal, minimumStepCost),
        start
    });

    while (!open.empty())
    {
        State current = open.top();
        open.pop();

        if (current.g != gScore[current.point.y][current.point.x])
            continue;

        // 终点作为当前 F 最小节点出堆时，路径才确定为最优。
        if (current.point == goal)
        {
            totalCost = current.g;
            return ReconstructPath(parent, hasParent, start, goal);
        }

        for (const auto& direction : directions)
        {
            Point next
            {
                current.point.x + direction[0],
                current.point.y + direction[1]
            };

            if (!IsWalkable(grid, next))
                continue;

            int tentativeG = current.g + grid[next.y][next.x];
            if (tentativeG >= gScore[next.y][next.x])
                continue;

            gScore[next.y][next.x] = tentativeG;
            parent[next.y][next.x] = current.point;
            hasParent[next.y][next.x] = true;

            open.push(State
            {
                tentativeG,
                Heuristic(next, goal, minimumStepCost),
                next
            });
        }
    }

    return {};
}

void PrintPath(const std::vector<Point>& path, int totalCost)
{
    if (path.empty())
    {
        std::cout << "No path found\n";
        return;
    }

    std::cout << "A* minimum total cost: " << totalCost << '\n';
    std::cout << "Steps: " << path.size() - 1 << '\n';
    for (std::size_t i = 0; i < path.size(); ++i)
    {
        if (i > 0)
            std::cout << " -> ";
        std::cout << '(' << path[i].x << ',' << path[i].y << ')';
    }
    std::cout << '\n';
}

int main()
{
    Grid grid =
    {
        { 1, 1, 1, 1, 1, 1, 1 },
        { 1, 0, 0, 0, 0, 0, 1 },
        { 1, 9, 9, 9, 9, 9, 1 },
        { 1, 1, 1, 1, 1, 1, 1 },
        { 1, 1, 1, 1, 1, 1, 1 }
    };

    int totalCost;
    std::vector<Point> path = FindPath(
        grid,
        Point{ 0, 2 },
        Point{ 6, 2 },
        totalCost
    );

    PrintPath(path, totalCost);
    return 0;
}
