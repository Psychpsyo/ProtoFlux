using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Core")]
    [NodeOverload("Core.Constant")]
    public class ValueConstant<T> : ValueFunctionNode<ExecutionContext, T>
        where T : unmanaged
    {
        public T Value;

        protected override T Compute(ExecutionContext context) => Value;
    }

    [NodeCategory("Core")]
    [NodeOverload("Core.Constant")]
    public class ObjectConstant<T> : ObjectFunctionNode<ExecutionContext, T>
    {
        public T Value;

        protected override T Compute(ExecutionContext context) => Value;
    }

    public static class ConstantHelper
    {
        public static ValueConstant<T> AddValueConstant<T>(this ExecutionRuntime<ExecutionContext> runtime, T value)
            where T : unmanaged
            => runtime.AddValueConstant<ExecutionContext, T>(value);

        public static ObjectConstant<T> AddObjectConstant<T>(this ExecutionRuntime<ExecutionContext> runtime, T value)
            => runtime.AddObjectConstant<ExecutionContext, T>(value);

        public static ValueConstant<T> AddValueConstant<C, T>(this ExecutionRuntime<C> runtime, T value)
            where C : ExecutionContext
            where T : unmanaged
        {
            var constant = runtime.AddNode<ValueConstant<T>>();

            constant.Value = value;

            return constant;
        }

        public static ObjectConstant<T> AddObjectConstant<C, T>(this ExecutionRuntime<C> runtime, T value)
            where C : ExecutionContext
        {
            var constant = runtime.AddNode<ObjectConstant<T>>();

            constant.Value = value;

            return constant;
        }
    }
}
