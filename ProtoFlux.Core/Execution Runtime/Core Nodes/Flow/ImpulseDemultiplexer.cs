using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Flow")]
    public class ImpulseDemultiplexer : VoidNode<ExecutionContext>
    {
        public override bool CanBeEvaluated => false;

        public readonly SyncOperationList Operations;
        public Continuation OnTriggered;
        public readonly ValueOutput<int> Index;

        public IOperation DoOperations(ExecutionContext context, int index)
        {
            Index.Write(index, context);
            return OnTriggered.Target;
        }
    }
}
