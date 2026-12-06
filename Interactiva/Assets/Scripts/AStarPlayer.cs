using System.Collections.Generic;

namespace MazeAI
{
    // Jugador A*: al empezar calcula el camino mas corto hasta la meta
    // (coste g = pasos dados, heuristica h = distancia Manhattan a la meta)
    // y despues lo sigue paso a paso.
    public class AStarPlayer : Player
    {
        readonly ForwardModel forward_model = new ForwardModel();
        List<Action> plan = null;

        public override void Reset() => plan = null;

        public override Action Think(Observation observation, float budget)
        {
            if (plan == null) plan = FindPath(observation);
            if (plan == null || plan.Count == 0) return null;

            Action action = plan[0];
            plan.RemoveAt(0);
            return action;
        }

        List<Action> FindPath(Observation start)
        {
            Pos? goal_or_null = start.GetGoalPosition();
            if (goal_or_null == null) return null;
            Pos goal = goal_or_null.Value;
            int columns = start.GetMazeColumns();

            int Key(Pos p) => p.row * columns + p.column;
            int H(Pos p) => System.Math.Abs(p.row - goal.row) + System.Math.Abs(p.column - goal.column);

            var open = new List<Observation> { start };                       // casillas por explorar
            var g = new Dictionary<int, int> { { Key(start.GetPosition()), 0 } };
            var came_from = new Dictionary<int, (int previous, Action action)>();

            while (open.Count > 0)
            {
                // Coge la casilla con menor f = g + h
                int best = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    Pos p = open[i].GetPosition(), b = open[best].GetPosition();
                    if (g[Key(p)] + H(p) < g[Key(b)] + H(b)) best = i;
                }
                Observation current = open[best];
                open.RemoveAt(best);
                Pos current_position = current.GetPosition();

                if (current.ReachedGoal())
                    return BuildPlan(came_from, Key(start.GetPosition()), Key(current_position));

                foreach (var action in current.GetListActions())
                {
                    Observation next = current.Clone();
                    forward_model.Test(next, action);
                    Pos next_position = next.GetPosition();
                    if (next_position == current_position || next.IsInAHole()) continue;   // pared o agujero

                    int new_g = g[Key(current_position)] + 1;
                    if (!g.ContainsKey(Key(next_position)) || new_g < g[Key(next_position)])
                    {
                        g[Key(next_position)] = new_g;
                        came_from[Key(next_position)] = (Key(current_position), action);
                        open.Add(next);
                    }
                }
            }
            return null;    // no hay camino
        }

        // Reconstruye la lista de acciones desde la meta hacia atras
        static List<Action> BuildPlan(Dictionary<int, (int previous, Action action)> came_from, int start, int goal)
        {
            var actions = new List<Action>();
            for (int k = goal; k != start; k = came_from[k].previous)
                actions.Insert(0, came_from[k].action);
            return actions;
        }

        public override string ToString() => "AStarPlayer";
    }
}
