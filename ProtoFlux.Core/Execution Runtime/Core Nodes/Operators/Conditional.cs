using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators")]
    [NodeName("?:")]
    [NodeOverload("Core.Conditional")]
    public class ValueConditional<T> : ValueFunctionNode<ExecutionContext, T>
        where T : unmanaged
    {
        public ValueInput<T> OnTrue;
        public ValueInput<T> OnFalse;

        public ValueArgument<bool> Condition;

        protected override T Compute(ExecutionContext context)
        {
            if (Condition.ReadValue(context))
                return OnTrue.Evaluate(context);
            else
                return OnFalse.Evaluate(context);
        }
    }

    [NodeCategory("Operators")]
    [NodeName("?:")]
    [NodeOverload("Core.Conditional")]
    public class ObjectConditional<T> : ObjectFunctionNode<ExecutionContext, T>
    {
        public ObjectInput<T> OnTrue;
        public ObjectInput<T> OnFalse;

        public ValueArgument<bool> Condition;

        protected override T Compute(ExecutionContext context)
        {
            if (Condition.ReadValue(context))
                return OnTrue.Evaluate(context);
            else
                return OnFalse.Evaluate(context);
        }
    }
}
