using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators/Packing")]
    [NodeName("Unpack Nullable")]
    [NodeOverload("Core.UnpackNullable")]
    public class UnpackNullable<T> : VoidNode<ExecutionContext>
        where T : unmanaged
    {
        public ObjectArgument<T?> Nullable;

        public readonly ValueOutput<T> Value;
        public readonly ValueOutput<bool> HasValue;

        protected override void ComputeOutputs(ExecutionContext context)
        {
            var value = Nullable.ReadObject(context);

            Value.Write(value ?? default, context);
            HasValue.Write(value.HasValue, context);
        }
    }

    // TODO!!! We can't use the following due to being constrained to C# 7.3 right now
    // When we move to newer version, let's reevaluate and see if we can make the versions above work with structs/value types
    // Or if we can pick up the bottom ones to handle types that fit on the stack
    /*[NodeOverload("Core.UnpackNullable")]
    public class UnpackValueNullable<T> : VoidNode<ExecutionContext>
    where T : unmanaged
    {
        public ValueInput<UnmanagedNullable<T>> Nullable;

        public readonly ValueOutput<T> Value;
        public readonly ValueOutput<bool> HasValue;

        public override void Evaluate(ExecutionContext context)
        {
            var value = Nullable.ReadValue(context);

            Value.Write(value ?? default, context);
            HasValue.Write(value.HasValue, context);
        }
    }*/
}
