using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    public delegate void DisplayHandler<C, T>(T value, C context);
    public delegate void ImpulseDisplayHandler<C>(C context);

    [NodeCategory("Core")]
    [NodeName("Display")]
    [NodeOverload("Core.Display")]
    public class ExternalValueDisplay<C, T> : VoidNode<C>, IExecutionChangeListener<C>
        where T : unmanaged
        where C : ExtendedExecutionContext<C>
    {
        [ChangeListener]
        public ValueInput<T> Input;

        public DisplayHandler<C, T> OnDisplay;

        public void Changed(C context)
        {
            var value = Input.Evaluate(context);

            OnDisplay?.Invoke(value, context);
        }
    }

    [NodeCategory("Core")]
    [NodeName("Display")]
    [NodeOverload("Core.Display")]
    public class ExternalObjectDisplay<C, T> : VoidNode<C>, IExecutionChangeListener<C>
        where C : ExtendedExecutionContext<C>
    {
        [ChangeListener]
        public ObjectInput<T> Input;

        public DisplayHandler<C, T> OnDisplay;

        public void Changed(C context)
        {
            var value = Input.Evaluate(context);

            OnDisplay?.Invoke(value, context);
        }
    }

    [NodeCategory("Core")]
    [NodeName("Pulse Display")]
    public class ExternalImpulseDisplay<C> : ActionNode<C>
        where C : ExecutionContext
    {
        public ImpulseDisplayHandler<C> OnPulsed;

        protected override IOperation Run(C context)
        {
            OnPulsed?.Invoke(context);
            return null;
        }
    }

    public class ExternalImpulseDisplay : ExternalImpulseDisplay<ExecutionContext>
    {

    }
}
