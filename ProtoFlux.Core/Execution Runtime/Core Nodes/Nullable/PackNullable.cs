using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators/Packing")]
    [NodeName("Pack Nullable")]
    [NodeOverload("Core.PackNullable")]
    public class PackNullable<T> : ObjectFunctionNode<ExecutionContext, T?>
        where T : unmanaged
    {
        public ValueArgument<T> Value;
        public ValueArgument<bool> HasValue;

        protected override T? Compute(ExecutionContext context)
        {
            if (HasValue.ReadValue(context))
                return Value.ReadValue(context);
            else
                return null;
        }
    }

    /*
    [NodeOverload("Core.PackNullable")]
    public class PackValueNullable<T> : ValueFunctionNode<ExecutionContext, UnmanagedNullable<T>>
        where T : unmanaged
    {
        public ValueInput<T> Value;
        public ValueInput<bool> HasValue;

        protected override UnmanagedNullable<T> Compute(ExecutionContext context)
        {
            if (HasValue.ReadValue(context))
                return Value.ReadValue(context);
            else
                return default;
        }
    }*/
}
