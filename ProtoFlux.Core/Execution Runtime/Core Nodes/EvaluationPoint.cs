using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Core")]
    [NodeName("Eval Point")]
    [NodeOverload("Core.EvaluationPoint")]
    public class ValueEvaluationPoint<T> : VoidNode<ExecutionContext>
        where T : unmanaged
    {
        public ValueInput<T> Input;
    }

    [NodeCategory("Core")]
    [NodeName("Eval Point")]
    [NodeOverload("Core.EvaluationPoint")]
    public class ObjectEvaluationPoint<T> : VoidNode<ExecutionContext>
    {
        public ObjectInput<T> Input;
    }
}
