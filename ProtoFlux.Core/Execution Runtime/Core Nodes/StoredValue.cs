using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Variables")]
    [NodeOverload("Core.Store")]
    public class StoredValue<T> : ValueFunctionNode<ExecutionContext, T>, IVariable<ExecutionContext, T>
        where T : unmanaged
    {
        ValueStore<T> _data;

        protected override T Compute(ExecutionContext context) => _data.Read(context);

        public T Read(ExecutionContext context) => _data.Read(context);
        public bool Write(T value, ExecutionContext context)
        {
            _data.Write(value, context);
            return true;
        }
    }

    [NodeCategory("Variables")]
    [NodeOverload("Core.Store")]
    public class StoredObject<T> : ObjectFunctionNode<ExecutionContext, T>, IVariable<ExecutionContext, T>
    {
        ObjectStore<T> _data;

        protected override T Compute(ExecutionContext context) => _data.Read(context);

        public T Read(ExecutionContext context) => _data.Read(context);
        public bool Write(T value, ExecutionContext context)
        {
            _data.Write(value, context);
            return true;
        }
    }
}
