using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution.Nodes
{
    [NodeCategory("Core")]
    [NodeOverload("Core.Demultiplex")]
    public class ValueDemultiplex<T> : VoidNode<ExecutionContext>
        where T : unmanaged
    {
        public ValueArgument<T> Value;
        public ValueArgument<T> DefaultValue;
        public ValueArgument<int> Index;

        public readonly ValueOutputList<T> ValueOutputs;

        protected override void ComputeOutputs(ExecutionContext context)
        {
            var _value = Value.ReadValue(context);
            var _default = DefaultValue.ReadValue(context);
            var _index = Index.ReadValue(context);

            for (int i = 0; i < ValueOutputs.Count; i++)
                ValueOutputs.GetOutput(i).Write(i == _index ? _value : _default, context);
        }
    }

    [NodeCategory("Core")]
    [NodeOverload("Core.Demultiplex")]
    public class ObjectDemultiplex<T> : VoidNode<ExecutionContext>
    {
        public ObjectArgument<T> Value;
        public ObjectArgument<T> DefaultValue;
        public ValueArgument<int> Index;

        public readonly ObjectOutputList<T> ValueOutputs;

        protected override void ComputeOutputs(ExecutionContext context)
        {
            var _value = Value.ReadObject(context);
            var _default = DefaultValue.ReadObject(context);
            var _index = Index.ReadValue(context);

            for (int i = 0; i < ValueOutputs.Count; i++)
                ValueOutputs.GetOutput(i).Write(i == _index ? _value : _default, context);
        }
    }
}
