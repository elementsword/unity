#include <algorithm>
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
    int cost;
    Point point;
};

struct CompareState
{
    bool operator()(const State& a, const State& b) const
    {
        return a.cost > b.cost;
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

// 0 是障碍，正数表示进入该格子的成本。所有成本必须非负。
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
    const int directions[4][2] =
    {
        { 1, 0 },
        { -1, 0 },
        { 0, 1 },
        { 0, -1 }
    };

    std::vector<std::vector<int>> distance(
        rows,
        std::vector<int>(columns, std::numeric_limits<int>::max())
    );
    std::vector<std::vector<Point>> parent(
        rows,
        std::vector<Point>(columns, Point{ -1, -1 })
    );
    std::vector<std::vector<bool>> hasParent(
        rows,
        std::vector<bool>(columns, false)
    );
    std::priority_queue<State, std::vector<State>, CompareState> open;

    distance[start.y][start.x] = 0;
    open.push(State{ 0, start });

    while (!open.empty())
    {
        State current = open.top();
        open.pop();

        if (current.cost != distance[current.point.y][current.point.x])
            continue;

        if (current.point == goal)
            break;

        for (const auto& direction : directions)
        {
            Point next
            {
                current.point.x + direction[0],
                current.point.y + direction[1]
            };

            if (!IsWalkable(grid, next))
                continue;

            int newCost = current.cost + grid[next.y][next.x];
            if (newCost >= distance[next.y][next.x])
                continue;

            distance[next.y][next.x] = newCost;
            parent[next.y][next.x] = current.point;
            hasParent[next.y][next.x] = true;
            open.push(State{ newCost, next });
        }
    }

    if (distance[goal.y][goal.x] == std::numeric_limits<int>::max())
        return {};

    totalCost = distance[goal.y][goal.x];
    return ReconstructPath(parent, hasParent, start, goal);
}

void PrintPath(const std::vector<Point>& path, int totalCost)
{
    if (path.empty())
    {
        std::cout << "No path found\n";
        return;
    }

    std::cout << "Dijkstra minimum total cost: " << totalCost << '\n';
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
