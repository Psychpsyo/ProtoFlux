using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using System.Reflection;
using ProtoFlux.Core;

namespace ProtoFlux.Runtimes.Execution;

public abstract class ExecutionNode<C> : Node, IExecutionNode<C>
    where C : ExecutionContext
{
    static ConcurrentDictionary<Type, ExecutionNodeMetadata> _metadataCache = new ConcurrentDictionary<Type, ExecutionNodeMetadata>();
    const BindingFlags OPERATION_BIND_FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    const BindingFlags LOCALS_BIND_FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    const BindingFlags STORES_BIND_FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    const BindingFlags GLOBAL_BIND_FLAGS = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public abstract void Evaluate(C context);
    public abstract bool CanBeEvaluated { get; }


    public virtual int FixedValueStackSize => ExecutionMetadata.FixedValueStackSize;
    public virtual int FixedObjectStackSize => ExecutionMetadata.FixedObjectStackSize;

    public virtual int FixedLocalsCount => ExecutionMetadata.FixedLocalsCount;
    public virtual int FixedValueLocalsSize => ExecutionMetadata.FixedValueLocalsSize;
    public virtual int FixedObjectLocalsSize => ExecutionMetadata.FixedObjectLocalsSize;

    public virtual int FixedStoresCount => ExecutionMetadata.FixedStoresCount;
    public virtual int FixedValueStoresSize => ExecutionMetadata.FixedValueStoresSize;
    public virtual int FixedObjectStoresSize => ExecutionMetadata.FixedObjectStoresSize;

    public int ValueStoreStartOffset { get; set; } = int.MinValue >> 1;
    public int ObjectStoreStartOffset { get; set; } = int.MinValue >> 1;

    public virtual int GetValueInputSize(int index)
    {
        var metadata = ExecutionMetadata;

        if (index < metadata.FixedInputCount)
            return metadata.FixedInputs[index].size;

        // must determine the size dynamically
        var input = GetDynamicInputList(ref index, out _);

        var type = input.GetInputType(index);

        return ExecutionHelper.SizeOf(type);
    }

    public virtual int GetInputStackOffset(int index) => ExecutionMetadata.FixedInputs[index].stackOffset;
    public virtual short[] GetDefaultStackLayout() => ExecutionMetadata.DefaultFixedStackLayout;
    public virtual int GetValueOutputSize(int index)
    {
        var metadata = ExecutionMetadata;

        if (index < metadata.FixedOutputCount)
        {
            var outputMetadata = metadata.FixedOutputs[index];

            if (outputMetadata.size <= 0)
                throw new InvalidOperationException($"Output with index {index} is not of value type");

            return outputMetadata.size;
        }

        var list = GetDynamicOutputList(ref index, out _);
        var type = list.GetOutputType(index);

        return ExecutionHelper.SizeOf(type);
    }

    public virtual bool IsOperationPassthrough(int index) => false;

    public virtual ExecutionOperationHandler<T> GetOperationHandler<T>(int index)
        where T : ExecutionContext
    {
        var method = GetHandlerMethod(index, false);

        if (method.ReturnType == typeof(void))
        {
            // use a void wrapper
            var targetType = typeof(VoidExecutionOperationHandler<T>);
            var voidHandler = (VoidExecutionOperationHandler<T>)Delegate.CreateDelegate(targetType, this, method);

            var wrapper = new VoidExecutionOperationWrapper<T>(voidHandler);
            return wrapper.Run;
        }
        else
        {
            var targetType = typeof(ExecutionOperationHandler<T>);

            return (ExecutionOperationHandler<T>)Delegate.CreateDelegate(targetType, this, method);
        }
    }

    public virtual AsyncExecutionOperationHandler<T> GetAsyncOperationHandler<T>(int index)
        where T : ExecutionContext
    {
        var method = GetHandlerMethod(index, true);

        if (method.ReturnType == typeof(Task))
        {
            // use a void wrapper
            var targetType = typeof(AsyncVoidExecutionOperationHandler<T>);
            var voidHandler = (AsyncVoidExecutionOperationHandler<T>)Delegate.CreateDelegate(targetType, this, method);

            var wrapper = new AsyncVoidExecutionOperationWrapper<T>(voidHandler);

            return wrapper.RunAsync;
        }
        else
        {
            var targetType = typeof(AsyncExecutionOperationHandler<T>);

            return (AsyncExecutionOperationHandler<T>)Delegate.CreateDelegate(targetType, this, method);
        }
    }

    public virtual void GlobalChanged<T>(int index, T value, C context)
    {
        var method = ExecutionMetadata.FixedGlobalRefs[index].Method;

        if (method.IsGenericMethodDefinition)
            method = method.MakeGenericMethod(typeof(T));

        var d = (ExecutionGlobalRefHandler<C, T>)method.CreateDelegate(typeof(ExecutionGlobalRefHandler<C, T>), this);

        d(value, context);
    }

    public virtual void ListGlobalChanged<T>(int listIndex, int index, T value, C context)
    {
        var method = ExecutionMetadata.DynamicGlobalRefs[listIndex].Method;

        if (method.IsGenericMethodDefinition)
            method = method.MakeGenericMethod(typeof(T));

        var methodType = typeof(ExecutionGlobalRefListHandler<C, T>);

        var d = (ExecutionGlobalRefListHandler<C, T>)method.CreateDelegate(methodType, this);

        d(index, value, context);
    }

    MethodInfo GetHandlerMethod(int index, bool async)
    {
        var metadata = ExecutionMetadata;
        var operation = metadata.FixedOperations[index];

        MethodInfo method;

        if (operation.Method == null)
        {
            // is self operation
            method = GetType().GetMethod(async ? "RunAsync" : "Run");
        }
        else
            method = operation.Method;

        return method;
    }

    public virtual ExecutionOperationHandler<T> GetDynamicOperationHandler<T>(int listIndex, int index)
        where T : ExecutionContext
    {
        var metadata = ExecutionMetadata;
        var list = metadata.DynamicOperations[listIndex];

        if (list.SyncMethod == null)
            throw new InvalidOperationException("Operation list doesn't support sync operations");

        var targetType = typeof(ExecutionListOperationHandler<T>);
        var target = (ExecutionListOperationHandler<T>)Delegate.CreateDelegate(targetType, this, list.SyncMethod);
        var wrapper = new ExecutionListOperationWrapper<T>(target, index);

        return wrapper.Execute;
    }

    public virtual AsyncExecutionOperationHandler<T> GetDynamicAsyncOperationHandler<T>(int listIndex, int index)
        where T : ExecutionContext
    {
        var metadata = ExecutionMetadata;
        var list = metadata.DynamicOperations[listIndex];

        if (list.AsyncMethod == null)
            throw new InvalidOperationException("Operation list doesn't support async operations");

        var targetType = typeof(AsyncExecutionListOperationHandler<T>);
        var target = (AsyncExecutionListOperationHandler<T>)Delegate.CreateDelegate(targetType, this, list.AsyncMethod);
        var wrapper = new AsyncExecutionListOperationWrapper<T>(target, index);

        return wrapper.ExecuteAsync;
    }


    public virtual DataClass GetLocalDataClass(int index) => ExecutionMetadata.FixedLocals[index].dataClass;
    public virtual Type GetLocalType(int index) => ExecutionMetadata.FixedLocals[index].type;
    public virtual int GetValueLocalSize(int index) => ExecutionMetadata.FixedLocals[index].valueSize;
    public virtual void SetLocalOffset(int index, int offset)
    {
        var field = ExecutionMetadata.FixedLocals[index].field;
        var offsetField = field.FieldType.GetField("offset", LOCALS_BIND_FLAGS);
        var value = field.GetValue(this);
        offsetField.SetValue(value, offset);
        field.SetValue(this, value);
    }

    public virtual DataClass GetStoreDataClass(int index) => ExecutionMetadata.FixedStores[index].dataClass;
    public virtual Type GetStoreType(int index) => ExecutionMetadata.FixedStores[index].type;
    public virtual int GetValueStoreSize(int index) => ExecutionMetadata.FixedStores[index].valueSize;
    public virtual void SetStoreOffset(int index, int offset)
    {
        var field = ExecutionMetadata.FixedStores[index].field;
        var offsetField = field.FieldType.GetField("offset", STORES_BIND_FLAGS);
        var value = field.GetValue(this);
        offsetField.SetValue(value, offset);
        field.SetValue(this, value);
    }

    public virtual ExecutionNodeMetadata ExecutionMetadata
    {
        get
        {
            var type = this.GetType();

            if (_metadataCache.TryGetValue(type, out var metadata))
                return metadata;

            var baseMetadata = base.Metadata;

            // generate metadata using reflection
            metadata = new ExecutionNodeMetadata();

            foreach (var input in baseMetadata.FixedInputs)
            {
                // conditional inputs do not affect the stack size
                if (input.IsConditional)
                    continue;

                switch (input.DataClass)
                {
                    case DataClass.Value:
                        var size = ExecutionHelper.SizeOf(input.InputType);
                        metadata.FixedValueStackSize += size;
                        break;

                    case DataClass.Object:
                        metadata.FixedObjectStackSize++;
                        break;

                    default:
                        throw new NotImplementedException("Unsupported data class");
                }
            }

            int valueStackOffset = -metadata.FixedValueStackSize;
            int objectStackOffset = -metadata.FixedObjectStackSize;

            foreach (var input in baseMetadata.FixedInputs)
            {
                switch (input.DataClass)
                {
                    case DataClass.Value:
                        var size = ExecutionHelper.SizeOf(input.InputType);

                        if (input.IsConditional)
                            metadata.FixedInputs.Add(new InputExecutionMetadata((short)size, -1));
                        else
                        {
                            metadata.FixedInputs.Add(new InputExecutionMetadata((short)size, (short)valueStackOffset));
                            valueStackOffset += size;
                        }
                        break;

                    case DataClass.Object:

                        if (input.IsConditional)
                            metadata.FixedInputs.Add(new InputExecutionMetadata(-1, -1));
                        else
                        {
                            metadata.FixedInputs.Add(new InputExecutionMetadata(-1, (short)objectStackOffset));
                            objectStackOffset++;
                        }
                        break;

                    default:
                        throw new NotImplementedException("Unsupported data class");
                }
            }

            foreach (var output in baseMetadata.FixedOutputs)
            {
                switch (output.DataClass)
                {
                    case DataClass.Value:
                        metadata.FixedOutputs.Add(new OutputExecutionMetadata((short)ExecutionHelper.SizeOf(output.OutputType)));
                        break;

                    case DataClass.Object:
                        metadata.FixedOutputs.Add(new OutputExecutionMetadata(-1));
                        break;

                    default:
                        throw new NotImplementedException("Unsupported data class");
                }
            }

            foreach (var operation in baseMetadata.FixedOperations)
            {
                if (operation.IsSelf)
                    metadata.FixedOperations.Add(new OperationExecutionMetadata());
                else
                {
                    // find a method with the right name
                    var method = type.FindMethodInHierarchy("Do" + operation.Name, OPERATION_BIND_FLAGS);

                    if (method == null)
                        throw new Exception($"Matching method not found for operation {operation.Name}");

                    // TODO!!! Validate signature?
                    metadata.FixedOperations.Add(new OperationExecutionMetadata(method));
                }
            }

            foreach (var operationList in baseMetadata.DynamicOperations)
            {
                MethodInfo syncMethod = null;
                MethodInfo asyncMethod = null;

                if (operationList.SupportsSync)
                {
                    syncMethod = type.FindMethodInHierarchy($"Do{operationList.Name}", OPERATION_BIND_FLAGS);

                    if (syncMethod == null)
                        throw new Exception($"Matching sync method not found for operation list {operationList.Name}");
                }

                if (operationList.SupportsAsync)
                {
                    asyncMethod = type.FindMethodInHierarchy($"Do{operationList.Name}Async", OPERATION_BIND_FLAGS);

                    if (asyncMethod == null)
                        throw new Exception($"Matching async method not found for operation list {operationList.Name}");
                }

                metadata.DynamicOperations.Add(new OperationListExecutionMetadata(syncMethod, asyncMethod));
            }

            foreach (var globalRef in baseMetadata.FixedGlobalRefs)
            {
                var method = type.FindMethodInHierarchy($"On{globalRef.Name}Changed", GLOBAL_BIND_FLAGS);

                if (method == null)
                    throw new Exception($"Matching GlobalRef change not found for {globalRef.Name}");

                metadata.FixedGlobalRefs.Add(new GlobalRefExecutionMetadata(method));
            }

            foreach (var globalRefList in baseMetadata.DynamicGlobalRefs)
            {
                var method = type.FindMethodInHierarchy($"On{globalRefList.Name}Changed", GLOBAL_BIND_FLAGS);

                if (method == null)
                    throw new Exception($"Matching GlobalRefList change not found for {globalRefList.Name}");

                metadata.DynamicGlobalRefs.Add(new GlobalRefListExecutionMetadata(method));
            }

            foreach (var @field in type.EnumerateAllInstanceFields(t => !t.IsGenericType || t.GetGenericTypeDefinition() != typeof(ExecutionNode<>)))
            {
                if (@field.FieldType.IsGenericType)
                {
                    var generic = @field.FieldType.GetGenericTypeDefinition();

                    if (generic == typeof(ValueLocal<>))
                        metadata.FixedLocals.Add(new LocalExecutionMetadata(@field, DataClass.Value));
                    else if (generic == typeof(ObjectLocal<>))
                        metadata.FixedLocals.Add(new LocalExecutionMetadata(@field, DataClass.Object));
                    else if (generic == typeof(ValueStore<>))
                        metadata.FixedStores.Add(new StoreExecutionMetadata(@field, DataClass.Value));
                    else if (generic == typeof(ObjectStore<>))
                        metadata.FixedStores.Add(new StoreExecutionMetadata(@field, DataClass.Object));
                }
            }

            foreach (var local in metadata.FixedLocals)
            {
                if (local.valueSize > 0)
                    metadata.FixedValueLocalsSize += local.valueSize;
                else
                    metadata.FixedObjectLocalsSize++;
            }

            foreach (var store in metadata.FixedStores)
            {
                if (store.valueSize > 0)
                    metadata.FixedValueStoresSize += store.valueSize;
                else
                    metadata.FixedObjectStoresSize++;
            }

            metadata.GenerateDefaultStackLayout();

            _metadataCache.TryAdd(type, metadata);

            return metadata;
        }
    }
}

public abstract class ValueFunctionNode<C, T> : ExecutionNode<C>, IValueOutput<T>
    where C : ExecutionContext
    where T : unmanaged
{
    public Node OwnerNode => this;

    public override int OutputCount => 1;

    public Type OutputType => typeof(T);
    public DataClass OutputDataClass => DataClass.Value;

    public override bool CanBeEvaluated => true;

    public override IOutput GetOutput(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return this;
    }

    public override Type GetOutputType(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return typeof(T);
    }

    public override DataClass GetOutputTypeClass(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return DataClass.Value;
    }

    public sealed override void Evaluate(C context)
    {
        var result = Compute(context);
        context.PopInputs();
        context.Values.Push(result);
    }

    protected abstract T Compute(C context);
}

public abstract class ObjectFunctionNode<C, T> : ExecutionNode<C>, IObjectOutput<T>
    where C : ExecutionContext
{
    public Node OwnerNode => this;

    public override int OutputCount => 1;

    public Type OutputType => typeof(T);

    public DataClass OutputDataClass => DataClass.Object;

    public override bool CanBeEvaluated => true;

    public override IOutput GetOutput(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return this;
    }

    public override Type GetOutputType(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return typeof(T);
    }

    public override DataClass GetOutputTypeClass(int index)
    {
        if (index != 0)
            throw new ArgumentOutOfRangeException(nameof(index));

        return DataClass.Object;
    }

    public sealed override void Evaluate(C context)
    {
        var result = Compute(context);
        context.PopInputs();
        context.Objects.Push(result);
    }

    protected abstract T Compute(C context);
}

public abstract class VoidNode<C> : ExecutionNode<C>
    where C : ExecutionContext
{
    public override bool CanBeEvaluated => true;

    public override void Evaluate(C context)
    {
        ComputeOutputs(context);
        context.PopInputs();
    }

    protected virtual void ComputeOutputs(C context) => throw new NotImplementedException($"Method Compute() is not implemented on derived type {GetType()}");
}

public interface IExecutionOperationNode : ISyncOperation
{
    ExecutionOperationHandler<C> GetHandler<C>() where C : ExecutionContext;
}

public interface IExecutionAsyncOperationNode : IAsyncOperation
{
    AsyncExecutionOperationHandler<C> GetAsyncHandler<C>() where C : ExecutionContext;
}

#region SYNC

public abstract class ActionNode<C> : ExecutionNode<C>, IExecutionOperationNode
    where C : ExecutionContext
{
    public Node OwnerNode => this;
    public ExecutionOperationHandler<C> Handler => Run;
    public override bool CanBeEvaluated => false;
    public override void Evaluate(C context) => throw new NotSupportedException("Evaluation is not supported for action nodes.");

    public virtual ExecutionOperationHandler<T> GetHandler<T>()
        where T : ExecutionContext
    {
        return (ExecutionOperationHandler<T>)(ExecutionOperationHandler<C>)Run;
    }

    protected abstract IOperation Run(C context);
}

public abstract class ActionFlowNode<C> : ActionNode<C>
    where C : ExecutionContext
{
    public Continuation Next;

    protected sealed override IOperation Run(C context)
    {
        Do(context);
        return Next.Target;
    }

    protected abstract void Do(C context);
}

public abstract class ActionBreakableFlowNode<C> : ActionNode<C>
    where C : ExecutionContext
{
    public Continuation Next;

    protected sealed override IOperation Run(C context)
    {
        if (Do(context))
            return Next.Target;
        else
            return null;
    }

    protected abstract bool Do(C context);
}

#endregion

#region ASYNC

public abstract class AsyncActionNode<C> : ExecutionNode<C>, IExecutionAsyncOperationNode
    where C : ExecutionContext
{
    public Node OwnerNode => this;
    public override bool CanBeEvaluated => false;
    public override void Evaluate(C context) => throw new NotSupportedException("Evaluation is not supported for action nodes.");

    public virtual AsyncExecutionOperationHandler<T> GetAsyncHandler<T>()
        where T : ExecutionContext
    {
        return (AsyncExecutionOperationHandler<T>)(AsyncExecutionOperationHandler<C>)RunAsync;
    }

    protected abstract Task<IOperation> RunAsync(C context);
}

public abstract class AsyncActionFlowNode<C> : AsyncActionNode<C>
    where C : ExecutionContext
{
    public Continuation Next;

    protected sealed override async Task<IOperation> RunAsync(C context)
    {
        await Do(context);
        return Next.Target;
    }

    protected abstract Task Do(C context);
}

public abstract class AsyncActionBreakableFlowNode<C> : AsyncActionNode<C>
    where C : ExecutionContext
{
    public Continuation Next;

    protected sealed override async Task<IOperation> RunAsync(C context)
    {
        if (await Do(context))
            return Next.Target;
        else
            return null;
    }

    protected abstract Task<bool> Do(C context);
}

#endregion
