using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Operators")]
    [NodeName("??", true)]
    [NodeOverload("Core.NullCoalesce")]
    public class NullCoalesce<T> : ObjectFunctionNode<ExecutionContext, T>
        where T : class
    {
        public ObjectArgument<T> A;
        public ObjectInput<T> B;

        protected override T Compute(ExecutionContext context)
        {
            var _a = A.ReadObject(context);

            if (_a != null)
                return _a;

            return B.Evaluate(context);
        }
    }

    [NodeCategory("Operators")]
    [NodeName("??")]
    [NodeOverload("Core.MultiNullCoalesce")]
    public class MultiNullCoalesce<T> : ObjectFunctionNode<ExecutionContext, T>
        where T : class
    {
        public readonly ObjectInputList<T> Operands;

        protected override T Compute(ExecutionContext context)
        {
            for (int i = 0; i < Operands.Count; i++)
            {
                var o = Operands.Evaluate(i, context);

                if (o != null)
                    return o;
            }

            return null;
        }
    }
}
