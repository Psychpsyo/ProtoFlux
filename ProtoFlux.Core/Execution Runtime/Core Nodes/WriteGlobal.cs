using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Core")]
    [NodeName("Write Global")]
    [NodeOverload("Core.WriteGlobal")]
    public class WriteValueToGlobal<C, T> : ActionNode<C>
        where C : ExecutionContext
        where T : unmanaged
    {
        public readonly GlobalRef<T> Global;

        public ValueInput<T> Value;

        public Continuation OnWritten;
        public Continuation OnFail;

        protected override IOperation Run(C context)
        {
            if (Global.Write(Value.Evaluate(context), context))
                return OnWritten.Target;
            else
                return OnFail.Target;
        }

        void OnGlobalChanged(T value, C context) {  }
    }

    [NodeCategory("Core")]
    [NodeName("Write Global")]
    [NodeOverload("Core.WriteGlobal")]
    public class WriteObjectToGlobal<C, T> : ActionNode<C>
        where C : ExecutionContext
    {
        public readonly GlobalRef<T> Global;

        public ObjectInput<T> Value;

        public Continuation OnWritten;
        public Continuation OnFail;

        protected override IOperation Run(C context)
        {
            if (Global.Write(Value.Evaluate(context), context))
                return OnWritten.Target;
            else
                return OnFail.Target;
        }

        void OnGlobalChanged(T value, C context) { }
    }
}
