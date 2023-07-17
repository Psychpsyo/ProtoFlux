using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Core")]
    [NodeName("Input")]
    [ChangeSource]
    [NodeOverload("Core.Input")]
    public class ExternalValueInput<C, T> : ValueFunctionNode<C, T>, IScopeEventListener<C>
        where C : ExtendedExecutionContext<C>
        where T : unmanaged
    {
        public T Value { get; private set; }

        Dictionary<NodeContextPath, ExecutionChangesDispatcher<C>> _changeListeners = new Dictionary<NodeContextPath, ExecutionChangesDispatcher<C>>();

        public void AddedToScope(C context)
        {
            var path = context.CaptureContextPath();
            var changes = context.Changes;

            _changeListeners.Add(path, changes);
        }

        public void RemovedFromScope(C context)
        {
            _changeListeners.Remove(context.CaptureContextPath());
        }

        public void SetValue(T value)
        {
            this.Value = value;

            foreach (var listener in _changeListeners)
                listener.Value.OutputChanged(new ElementPath<IOutput>(this, listener.Key));
        }

        protected override T Compute(C context) => Value;
    }

    [NodeCategory("Core")]
    [NodeName("Input")]
    [ChangeSource]
    [NodeOverload("Core.Input")]
    public class ExternalObjectInput<C, T> : ObjectFunctionNode<C, T>, IScopeEventListener<C>
        where C : ExtendedExecutionContext<C>
    {
        public T Value { get; private set; }

        Dictionary<NodeContextPath, ExecutionChangesDispatcher<C>> _changeListeners = new Dictionary<NodeContextPath, ExecutionChangesDispatcher<C>>();

        public void AddedToScope(C context)
        {
            var path = context.CaptureContextPath();
            var changes = context.Changes;

            _changeListeners.Add(path, changes);
        }

        public void RemovedFromScope(C context)
        {
            _changeListeners.Remove(context.CaptureContextPath());
        }

        public void SetValue(T value)
        {
            this.Value = value;

            foreach (var listener in _changeListeners)
                listener.Value.OutputChanged(new ElementPath<IOutput>(this, listener.Key));
        }

        protected override T Compute(C context) => Value;
    }

    [NodeCategory("Core")]
    [NodeName("Call")]
    public class ExternalCall<C> : VoidNode<C>
        where C : ExecutionContext
    {
        public Call Target;

        public void Execute(C context) => Target.Execute(context);
    }

    [NodeCategory("Core")]
    [NodeName("Async Call")]
    public class ExternalAsyncCall<C> : VoidNode<C>
        where C : ExecutionContext
    {
        public AsyncCall Target;

        public Task Execute(C context) => Target.ExecuteAsync(context);
    }
}
