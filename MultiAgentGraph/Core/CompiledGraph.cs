using Microsoft.VisualBasic;
using MultiAgentGraph.Checkpointing;

namespace MultiAgentGraph.Core
{
    public class CompiledGraph
    {
        private readonly Dictionary<string, Func<GraphState, Task<GraphState>>> _nodes;
        private readonly Dictionary<string, string> _directEdges;
        private readonly Dictionary<string, Func<GraphState, string>> _conditionalEdges;
        private readonly string _entryPoint;
        private readonly HashSet<string> _finishPoints;
        private readonly ICheckpointer _checkpointer;

        internal CompiledGraph(
            Dictionary<string, Func<GraphState, Task<GraphState>>> nodes,
            Dictionary<string, string> directEdges,
            Dictionary<string, Func<GraphState, string>> conditionalEdges,
            string entryPoint,
            HashSet<string> finishPoints,
            ICheckpointer checkpointer)
        {
            _nodes = new(nodes);
            _directEdges = new(directEdges);
            _conditionalEdges = new(conditionalEdges);
            _entryPoint = entryPoint;
            _finishPoints = new(finishPoints);
            _checkpointer = checkpointer;
        }

        public async Task<GraphState> InvokeAsync(GraphState state, int maxIterations = 25)
        {
            state.CurrentNode = _entryPoint;
            state.Iterations = 0;

            while (!state.IsCompleted && state.Iterations < maxIterations)
            {
                var currentNode = state.CurrentNode;

                if (currentNode == Constants.END)
                {
                    state.IsCompleted = true;
                    break;
                }

                if (!_nodes.TryGetValue(currentNode, out var nodeAction))
                {
                    state.Error = $"Node '{currentNode}' not found in graph.";
                    state.IsCompleted = true;
                    break;
                }

                state.ExecutionPath.Add(currentNode);
                state.Iterations++;

                try
                {
                    state = await nodeAction(state);
                }
                catch (Exception ex)
                {
                    state.Error = $"Error in node '{currentNode}': {ex.Message}";
                    state.IsCompleted = true;
                    break;
                }

                if (_checkpointer != null)
                    await _checkpointer.SaveAsync(state.Iterations.ToString(), state);

                if (_finishPoints.Contains(currentNode) && !_conditionalEdges.ContainsKey(currentNode) && !_directEdges.ContainsKey(currentNode))
                {
                    state.IsCompleted = true;
                    break;
                }

                var nextNode = ResolveNextNode(currentNode, state);
                if (nextNode == null)
                {
                    state.IsCompleted = true;
                    break;
                }

                state.CurrentNode = nextNode;
            }

            if (state.Iterations >= maxIterations && !state.IsCompleted)
            {
                state.Error = "Max iterations reached.";
                state.IsCompleted = true;
            }

            return state;
        }

        private string ResolveNextNode(string currentNode, GraphState state)
        {
            if (_conditionalEdges.TryGetValue(currentNode, out var router))
                return router(state);

            if (_directEdges.TryGetValue(currentNode, out var next))
                return next;

            return null;
        }
    }

}
