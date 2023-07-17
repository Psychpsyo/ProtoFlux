using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators")]
    [NodeName("Is Null", true)]
    [NodeOverload("Core.IsNull")]
    public class IsNull<T> : ValueFunctionNode<ExecutionContext, bool>
        where T : class
    {
        public ObjectArgument<T> Instance;

        protected override bool Compute(ExecutionContext context) => Instance.ReadObject(context) == null;
    }

    [NodeCategory("Operators")]
    [NodeName("NOT Null", true)]
    [NodeOverload("Core.NotNull")]
    public class NotNull<T> : ValueFunctionNode<ExecutionContext, bool>
        where T : class
    {
        public ObjectArgument<T> Instance;

        protected override bool Compute(ExecutionContext context) => Instance.ReadObject(context) != null;
    }
}
