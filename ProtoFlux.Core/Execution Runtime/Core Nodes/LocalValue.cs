using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Variables/Local")]
    [NodeOverload("Core.Local")]
    public class LocalValue<T> : ValueFunctionNode<ExecutionContext, T>, IVariable<ExecutionContext, T>
        where T : unmanaged
    {
        ValueLocal<T> _data;

        protected override T Compute(ExecutionContext context) => _data.Read(context);

        public T Read(ExecutionContext context) => _data.Read(context);
        public bool Write(T value, ExecutionContext context)
        {
            _data.Write(value, context);
            return true;
        }
    }

    [NodeCategory("Variables/Local")]
    [NodeOverload("Core.Local")]
    public class LocalObject<T> : ObjectFunctionNode<ExecutionContext, T>, IVariable<ExecutionContext, T>
    {
        ObjectLocal<T> _data;

        protected override T Compute(ExecutionContext context) => _data.Read(context);

        public T Read(ExecutionContext context) => _data.Read(context);
        public bool Write(T value, ExecutionContext context)
        {
            _data.Write(value, context);
            return true;
        }
    }
}
