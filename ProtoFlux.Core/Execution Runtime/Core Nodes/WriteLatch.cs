using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    public abstract class WriteLatchBase<C, T> : VoidNode<C>
        where C : ExecutionContext
    {
        public Continuation OnSet;
        public Continuation OnReset;
        public Continuation OnFail;

        [PossibleContinuations(nameof(OnSet), nameof(OnFail))]
        public readonly Operation Set;
        [PossibleContinuations(nameof(OnReset), nameof(OnFail))]
        public readonly Operation Reset;

        public IOperation DoSet(C context)
        {
            var variable = GetVariable(context);

            if (variable?.Write(GetSetValue(variable, context), context) ?? false)
                return OnSet.Target;
            else
                return OnFail.Target;
        }

        public IOperation DoReset(C context)
        {
            var variable = GetVariable(context);

            if (variable?.Write(GetResetValue(variable, context), context) ?? false)
                return OnReset.Target;
            else
                return OnFail.Target;
        }

        protected abstract IVariable<C, T> GetVariable(C context);

        protected abstract T GetSetValue(IVariable<C, T> variable, C context);
        protected abstract T GetResetValue(IVariable<C, T> variable, C context);
    }

    [NodeCategory("Actions")]
    [NodeName("Write Latch")]
    [NodeOverload("Core.WriteLatch")]
    public class ValueWriteLatch<C, T> : WriteLatchBase<C, T>
        where C : ExecutionContext
        where T : unmanaged
    {
        public Reference<IVariable<C, T>> Variable;

        public ValueInput<T> SetValue;
        public ValueInput<T> ResetValue;

        protected override IVariable<C, T> GetVariable(C context) => Variable.Target;
        protected override T GetSetValue(IVariable<C, T> variable, C context) => SetValue.Evaluate(context);
        protected override T GetResetValue(IVariable<C, T> variable, C context) => ResetValue.Evaluate(context);
    }

    [NodeCategory("Actions")]
    [NodeName("Write Latch")]
    [NodeOverload("Core.WriteLatch")]
    public class ObjectWriteLatch<C, T> : WriteLatchBase<C, T>
        where C : ExecutionContext
    {
        public Reference<IVariable<C, T>> Variable;

        public ObjectInput<T> SetValue;
        public ObjectInput<T> ResetValue;

        protected override IVariable<C, T> GetVariable(C context) => Variable.Target;
        protected override T GetSetValue(IVariable<C, T> variable, C context) => SetValue.Evaluate(context);
        protected override T GetResetValue(IVariable<C, T> variable, C context) => ResetValue.Evaluate(context);
    }

    [NodeCategory("Actions/Indirect")]
    [NodeName("Indirect Write Latch")]
    [NodeOverload("Core.IndirectWriteLatch")]
    public class ValueIndirectWriteLatch<C, T> : WriteLatchBase<C, T>
        where C : ExecutionContext
        where T : unmanaged
    {
        public ObjectInput<IVariable<C, T>> Variable;

        public ValueInput<T> SetValue;
        public ValueInput<T> ResetValue;

        protected override IVariable<C, T> GetVariable(C context) => Variable.Evaluate(context);
        protected override T GetSetValue(IVariable<C, T> variable, C context) => SetValue.Evaluate(context);
        protected override T GetResetValue(IVariable<C, T> variable, C context) => ResetValue.Evaluate(context);
    }

    [NodeCategory("Actions/Indirect")]
    [NodeName("Indirect Write Latch")]
    [NodeOverload("Core.IndirectWriteLatch")]
    public class ObjectIndirectWriteLatch<C, T> : WriteLatchBase<C, T>
        where C : ExecutionContext
    {
        public ObjectInput<IVariable<C, T>> Variable;

        public ObjectInput<T> SetValue;
        public ObjectInput<T> ResetValue;

        protected override IVariable<C, T> GetVariable(C context) => Variable.Evaluate(context);
        protected override T GetSetValue(IVariable<C, T> variable, C context) => SetValue.Evaluate(context);
        protected override T GetResetValue(IVariable<C, T> variable, C context) => ResetValue.Evaluate(context);
    }

    public class ValueWriteLatch<T> : ValueWriteLatch<ExecutionContext, T>
        where T : unmanaged
    {

    }

    public class ObjectWriteLatch<T> : ObjectWriteLatch<ExecutionContext, T>
    {

    }

    public class ValueIndirectWriteLatch<T> : ValueIndirectWriteLatch<ExecutionContext, T>
    where T : unmanaged
    {

    }

    public class ObjectIndirectWriteLatch<T> : ObjectIndirectWriteLatch<ExecutionContext, T>
    {

    }
}
