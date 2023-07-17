using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    public abstract class WriteBase<C, T> : ActionNode<C>
        where C : ExecutionContext
    {
        public Continuation OnWritten;
        public Continuation OnFail;

        protected abstract IVariable<C, T> GetVariable(C context);
        protected abstract T GetValue(IVariable<C, T> variable, C context);

        protected override IOperation Run(C context)
        {
            var variable = GetVariable(context);

            if (variable?.Write(GetValue(variable, context), context) ?? false)
                return OnWritten.Target;
            else
                return OnFail.Target;
        }
    }

    [NodeCategory("Actions")]
    [NodeName("Write")]
    [NodeOverload("Core.Write")]
    public class ValueWrite<C, T> : WriteBase<C, T>
        where C : ExecutionContext
        where T : unmanaged
    {
        public Reference<IVariable<C, T>> Variable;
        public ValueInput<T> Value;

        protected sealed override IVariable<C, T> GetVariable(C context) => Variable.Target;
        protected sealed override T GetValue(IVariable<C, T> variable, C context) => Value.Evaluate(context);
    }

    [NodeCategory("Actions")]
    [NodeName("Write")]
    [NodeOverload("Core.Write")]
    public class ObjectWrite<C, T> : WriteBase<C, T>
        where C : ExecutionContext
    {
        public Reference<IVariable<C, T>> Variable;
        public ObjectInput<T> Value;

        protected sealed override IVariable<C, T> GetVariable(C context) => Variable.Target;
        protected sealed override T GetValue(IVariable<C, T> variable, C context) => Value.Evaluate(context);
    }

    [NodeCategory("Actions/Indirect")]
    [NodeName("Indirect Write")]
    [NodeOverload("Core.IndirectWrite")]
    public class ValueIndirectWrite<C, T> : WriteBase<C, T>
        where C : ExecutionContext
        where T : unmanaged
    {
        public ObjectInput<IVariable<C, T>> Variable;
        public ValueInput<T> Value;

        protected sealed override IVariable<C, T> GetVariable(C context) => Variable.Evaluate(context);
        protected sealed override T GetValue(IVariable<C, T> variable, C context) => Value.Evaluate(context);
    }

    [NodeCategory("Actions/Indirect")]
    [NodeName("Indirect Write")]
    [NodeOverload("Core.IndirectWrite")]
    public class ObjectIndirectWrite<C, T> : WriteBase<C, T>
    where C : ExecutionContext
    {
        public ObjectInput<IVariable<C, T>> Variable;
        public ObjectInput<T> Value;

        protected sealed override IVariable<C, T> GetVariable(C context) => Variable.Evaluate(context);
        protected sealed override T GetValue(IVariable<C, T> variable, C context) => Value.Evaluate(context);
    }

    public class ValueWrite<T> : ValueWrite<ExecutionContext, T>
        where T : unmanaged
    {

    }

    public class ObjectWrite<T> : ObjectWrite<ExecutionContext, T>
    {

    }

    public class ValueIndirectWrite<T> : ValueIndirectWrite<ExecutionContext, T>
        where T : unmanaged
    {

    }

    public class ObjectIndirectWrite<T> : ObjectIndirectWrite<ExecutionContext, T>
    {

    }
}
