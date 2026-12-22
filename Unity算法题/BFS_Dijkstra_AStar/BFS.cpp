#include <algorithm>
#include <iostream>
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

// BFS 把所有可行走格子的移动成本都视为 1，得到最少步数路径。
std::vector<Point> FindPath(const Grid& grid, Point start, Point goal)
{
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

    std::queue<Point> open;
    std::vector<std::vector<bool>> visited(
        rows,
        std::vector<bool>(columns, false)
    );
    std::vector<std::vector<Point>> parent(
        rows,
        std::vector<Point>(columns, Point{ -1, -1 })
    );
    std::vector<std::vector<bool>> hasParent(
        rows,
        std::vector<bool>(columns, false)
    );

    open.push(start);
    visited[start.y][start.x] = true;

    while (!open.empty())
    {
        Point current = open.front();
        open.pop();

        if (current == goal)
            return ReconstructPath(parent, hasParent, start, goal);

        for (const auto& direction : directions)
        {
            Point next
            {
                current.x + direction[0],
                current.y + direction[1]
            };

            if (!IsWalkable(grid, next))
                continue;
            if (visited[next.y][next.x])
                continue;

            visited[next.y][next.x] = true;
            parent[next.y][next.x] = current;
            hasParent[next.y][next.x] = true;
            open.push(next);
        }
    }

    return {};
}

void PrintPath(const std::vector<Point>& path)
{
    if (path.empty())
    {
        std::cout << "No path found\n";
        return;
    }

    std::cout << "BFS minimum steps: " << path.size() - 1 << '\n';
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

    PrintPath(FindPath(grid, Point{ 0, 2 }, Point{ 6, 2 }));
    return 0;
}
