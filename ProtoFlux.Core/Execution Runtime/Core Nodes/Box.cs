using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators")]
    [NodeOverload("Core.Box")]
    public class Box<T> : ObjectFunctionNode<ExecutionContext, object>
        where T : unmanaged
    {
        public ValueArgument<T> Input;

        protected override object Compute(ExecutionContext context) => Input.ReadValue(context);
    }
}
