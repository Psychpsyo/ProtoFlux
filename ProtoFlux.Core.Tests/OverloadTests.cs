using ProtoFlux.Core;
using ProtoFlux.Runtimes.Execution;
using ProtoFlux.Runtimes.Execution.Nodes;
using ExecutionContext = ProtoFlux.Runtimes.Execution.ExecutionContext;
using ProtoFlux.Core.TestNodes;
using NuGet.Frameworks;
using System.IO.Pipes;
using ProtoFlux.Runtimes.Execution.Nodes.Casts;
using System.Collections;
using ProtoFlux.Runtimes.Execution.Nodes.Collections;
using ProtoFlux.Runtimes.Execution.Nodes.Collections.Math;

namespace ProtoFlux.Core.Tests
{
    [TestClass]
    public class OverloadTests
    {
        [TestMethod]
        public void SimpleOverload()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var addInt = runtime.AddNode<TestAddNodeInt>();

            runtime.AddExport(addInt);

            inputFloat.Value = 0.42f;
            inputInt.Value = 42;

            var result = runtime.ConnectInput(addInt, nameof(addInt.A), inputInt);

            Assert.IsTrue(result.connected);
            Assert.AreEqual(null, result.overload);

            result = runtime.ConnectInput(addInt, nameof(addInt.B), inputFloat);

            Assert.IsTrue(result.connected);
            Assert.AreNotEqual(null, result.overload);
            Assert.AreEqual(1, result.conversions?.Count);

            var addFloat = result.overload.GetSwappedNode(addInt);

            Assert.AreNotEqual(addInt, addFloat);
            Assert.AreEqual(typeof(TestAddNodeFloat), addFloat.GetType());

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputFloat.Value + inputInt.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void SimpleValueCast()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var addInt = runtime.AddNode<TestAddNodeInt>();

            runtime.AddExport(addInt);

            inputFloat.Value = 0.42f;
            inputInt.Value = 42;

            // Connect float first to force the overload swap
            var result = runtime.ConnectInput(addInt, nameof(addInt.B), inputFloat);

            Assert.IsTrue(result.connected);
            Assert.AreNotEqual(null, result.overload);
            Assert.AreEqual(0, result.conversions?.Count ?? 0);

            var swappedAdd = result.overload.GetSwappedNode(addInt);

            result = runtime.ConnectInput(swappedAdd, nameof(addInt.A), inputInt);

            Assert.IsTrue(result.connected);
            Assert.AreEqual(null, result.overload);
            Assert.AreEqual(1, result.conversions?.Count ?? 0);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputFloat.Value + inputInt.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void SimpleValueToObjectCast()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputObject = runtime.AddNode<ObjectConstant<object>>();
            var equals = runtime.AddNode<ObjectEquals<object>>();

            runtime.AddExport(equals);

            inputFloat.Value = 0.42f;
            inputObject.Value = inputFloat.Value;

            equals.A.Source = inputObject;

            // Connect float first to force the overload swap
            var result = runtime.ConnectInput(equals, nameof(equals.B), inputFloat);

            Assert.IsTrue(result.connected);
            Assert.AreEqual(null, result.overload);
            Assert.AreEqual(1, result.conversions?.Count ?? 0);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(true, context.Values.Pop<bool>());
        }

        [TestMethod]
        public void CharToStringCast()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputChar = runtime.AddNode<ValueConstant<char>>();
            inputChar.Value = 'a';

            var inputString = runtime.AddNode<ObjectConstant<string>>();
            inputString.Value = "Test";

            var add = runtime.AddNode<TestStringConcatNode>();
            runtime.AddExport(add);

            add.A.Source = inputString;

            var result = runtime.ConnectInput(add, nameof(add.B), inputChar);

            Assert.IsTrue(result.connected);
            Assert.AreEqual(result.conversions.Count, 1);
            Assert.IsInstanceOfType(result.conversions[0].conversion, typeof(TestCast_char_string));

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual("Testa", context.Objects.Pop<string>());
        }

        [TestMethod]
        public void SimpleNullableToObjectCast()
        {
            // This unit test is Cyro's fault... AGAIN! :D
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ObjectConstant<float?>>();
            var inputObject = runtime.AddNode<ObjectConstant<object>>();
            var equals = runtime.AddNode<ObjectEquals<object>>();

            runtime.AddExport(equals);

            inputFloat.Value = 0.42f;
            inputObject.Value = inputFloat.Value;

            equals.A.Source = inputObject;

            // Connect float first to force the overload swap
            var result = runtime.ConnectInput(equals, nameof(equals.B), inputFloat);

            Assert.IsTrue(result.connected);
            Assert.AreEqual(null, result.overload);
            Assert.AreEqual(1, result.conversions?.Count ?? 0);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(true, context.Values.Pop<bool>());
        }

        [TestMethod]
        public void SimpleObjectCast()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputList = runtime.AddNode<ObjectConstant<List<int>>>();
            var inputIList = runtime.AddNode<ObjectConstant<IList>>();
            var equals = runtime.AddNode<ObjectEquals<IList>>();

            runtime.AddExport(equals);

            inputList.Value = new List<int>();
            inputIList.Value = inputList.Value;

            // Connect float first to force the overload swap
            var result = runtime.ConnectInput(equals, nameof(equals.A), inputIList);

            Assert.IsTrue(result.connected, "Input is of same type, should connect");
            Assert.AreEqual(null, result.overload, "No overloading will happen because node is already at the right type");
            Assert.AreEqual(0, result.conversions?.Count ?? 0, "No casting will happen because input is already of the right type");

            result = runtime.ConnectInput(equals, nameof(equals.B), inputList);

            Assert.IsTrue(result.connected, "Input is castable, should connect");
            Assert.AreEqual(null, result.overload, "Since there's already input connected, overload will not occur");
            Assert.AreEqual(1, result.conversions?.Count ?? 0, "Cast should be inserted");

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.IsTrue(context.Values.Pop<bool>(), "Both inputs are the same and should thus equal");
        }


        [TestMethod]
        public void SimpleExplicitObjectCast()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputList = runtime.AddNode<ObjectConstant<List<int>>>();
            var inputIList = runtime.AddNode<ObjectConstant<IList>>();
            var equals = runtime.AddNode<ObjectEquals<List<int>>>();

            runtime.AddExport(equals);

            inputList.Value = new List<int>();
            inputIList.Value = inputList.Value;

            // Connect float first to force the overload swap
            var result = runtime.ConnectInput(equals, nameof(equals.A), inputList);

            Assert.IsTrue(result.connected, "Input is of same type, should connect");
            Assert.AreEqual(null, result.overload, "No overloading will happen because node is already at the right type");
            Assert.AreEqual(0, result.conversions?.Count ?? 0, "No casting will happen because input is already of the right type");

            result = runtime.ConnectInput(equals, nameof(equals.B), inputIList, explicitCast: false);

            Assert.IsFalse(result.connected, "Without explicit cast enabled, we cannot force interface to specific object");

            result = runtime.ConnectInput(equals, nameof(equals.B), inputIList, explicitCast: true);

            Assert.IsTrue(result.connected, "Input is explicit castable, should connect");
            Assert.AreEqual(null, result.overload, "Since there's already input connected, overload will not occur");
            Assert.AreEqual(1, result.conversions?.Count ?? 0, "Cast should be inserted");

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.IsTrue(context.Values.Pop<bool>(), "Both inputs are the same and should thus equal");
        }

        [TestMethod]
        public void SingleGenericParamToTwo()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExtendedExecutionContext>>();

            var write = runtime.AddNode<ValueWrite<int>>();
            var local = runtime.AddNode<ExtendedContextLocalValue<float>>();
            var value = runtime.AddValueConstant<ExtendedExecutionContext, float>(42f);

            runtime.AddImpulseImport(write);
            runtime.AddExport(local);

            var result = runtime.SetReference(write, nameof(write.Variable), local);

            Assert.IsTrue(result.connected);
            Assert.IsNotNull(result.overload);

            var swappedWrite = result.overload.GetSwappedNode(write);

            Assert.IsInstanceOfType(swappedWrite, typeof(ValueWrite<ExtendedExecutionContext, float>));

            runtime.ConnectInput(swappedWrite, nameof(write.Value), value);

            runtime.Rebuild();

            var context = new ExtendedExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.ExecuteImpulseImport(0, context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(value.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void InterfaceReferenceOverload()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExtendedExecutionContext>>();

            var write = runtime.AddNode<ValueIndirectWrite<ExecutionContext, float>>();
            var refToObj = runtime.AddNode<ReferenceToOutput<IVariable<ExecutionContext, float>>>();
            var local = runtime.AddNode<ExtendedContextLocalValue<float>>();
            var value = runtime.AddValueConstant(42f);

            runtime.AddImpulseImport(write);
            runtime.AddExport(local);

            write.Variable.Source = refToObj;
            write.Value.Source = value;

            var result = runtime.SetReference(refToObj, nameof(refToObj.Reference), local);

            Assert.IsTrue(result.connected);
            Assert.IsNotNull(result.overload);
            Assert.AreEqual(0, result.overload.InsertedCasts.Count);

            var swappedRef = result.overload.GetSwappedNode(refToObj);
            var swappedWrite = result.overload.GetSwappedNode(write);

            var swappedRefType = swappedRef.GetType();
            var swappedWriteType = swappedWrite.GetType();

            Console.WriteLine(swappedRefType.GetNiceTypeName());
            Console.WriteLine(swappedWriteType.GetNiceTypeName());

            runtime.Rebuild();

            var context = new ExtendedExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.ExecuteImpulseImport(0, context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(value.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void ReferenceToObjectInsertion()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var write = runtime.AddNode<ValueIndirectWrite<int>>();
            var local = runtime.AddNode<LocalValue<float>>();
            var value = runtime.AddValueConstant<float>(42f);

            runtime.AddImpulseImport(write);
            runtime.AddExport(local);

            var result = runtime.ConnectInput(write, nameof(write.Variable), local);

            Assert.IsTrue(result.connected, "Connection should be able to auto-inject ReferenceToOutput and overload the node appropriatelly");
            Assert.AreEqual(1, result.conversions?.Count ?? 0, "There should be one injected conversion - ReferenceToOutput");
            Assert.IsNotNull(result.overload, "The node had to be overloaded from int to float version of write");
            Assert.AreEqual(typeof(ReferenceToOutput<IVariable<ExecutionContext, float>>), result.conversions[0].conversion.GetType());

            runtime.ConnectInput(result.overload.GetSwappedNode(write), nameof(write.Value), value);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.ExecuteImpulseImport(0, context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(value.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void ValueObjectOverloads()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var inputListInt = runtime.AddNode<ObjectConstant<List<int>>>();
            var inputString = runtime.AddNode<ObjectConstant<string>>();
            var relay = runtime.AddNode<ValueRelay<byte>>();

            var overload = runtime.ConnectInput(relay, nameof(relay.Input), inputFloat).overload;
            Assert.AreNotEqual(null, overload);
            var overloadedRelay = overload.GetSwappedNode(relay);
            Assert.AreEqual(typeof(ValueRelay<float>), overloadedRelay.GetType());

            overload = runtime.ConnectInput(overloadedRelay, nameof(relay.Input), inputListInt).overload;
            Assert.AreNotEqual(null, overload);
            overloadedRelay = overload.GetSwappedNode(overloadedRelay);
            Assert.AreEqual(typeof(ObjectRelay<List<int>>), overloadedRelay.GetType());

            overload = runtime.ConnectInput(overloadedRelay, nameof(relay.Input), inputInt).overload;
            Assert.AreNotEqual(null, overload);
            overloadedRelay = overload.GetSwappedNode(overloadedRelay);
            Assert.AreEqual(typeof(ValueRelay<int>), overloadedRelay.GetType());


            overload = runtime.ConnectInput(overloadedRelay, nameof(relay.Input), inputString).overload;
            Assert.AreNotEqual(null, overload);
            overloadedRelay = overload.GetSwappedNode(overloadedRelay);
            Assert.AreEqual(typeof(ObjectRelay<string>), overloadedRelay.GetType());
        }

        [TestMethod]
        public void GenericOverload()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputByte = runtime.AddNode<ValueConstant<byte>>();
            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var intRelay = runtime.AddNode<ValueRelay<int>>();

            runtime.AddExport(intRelay);

            inputByte.Value = 4;
            inputFloat.Value = 0.42f;
            inputInt.Value = 42;

            var overload = runtime.ConnectInput(intRelay, nameof(intRelay.Input), inputInt).overload;

            Assert.AreEqual(null, overload);

            overload = runtime.ConnectInput(intRelay, nameof(intRelay.Input), inputByte).overload;

            Assert.AreNotEqual(null, overload);

            var byteRelay = overload.GetSwappedNode(intRelay);

            Assert.AreEqual(typeof(ValueRelay<byte>), byteRelay.GetType());

            overload = runtime.ConnectInput(byteRelay, nameof(intRelay.Input), inputFloat).overload;

            Assert.AreNotEqual(null, overload);

            var floatRelay = overload.GetSwappedNode(byteRelay);

            Assert.AreEqual(typeof(ValueRelay<float>), floatRelay.GetType());

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputFloat.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void GenericValidation()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputBool = runtime.AddNode<ValueConstant<bool>>();
            var node = runtime.AddNode<TestGenericTypeValidation<int>>();

            runtime.AddExport(node);

            var result = runtime.ConnectInput(node, nameof(node.Input), inputFloat);

            Assert.IsTrue(result.connected);
            Assert.AreNotEqual(null, result.overload);

            var newNode = result.overload.GetSwappedNode(node);

            result = runtime.ConnectInput(newNode, nameof(node.Input), inputBool);

            Assert.IsFalse(result.connected, "This node specifically forbids boolean as generic argument, should fail.");
        }

        [TestMethod]
        public void GenericOverloadWithMultipleInputs()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputByte = runtime.AddNode<ValueConstant<byte>>();
            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputBool = runtime.AddNode<ValueConstant<bool>>();
            var genericConditional = runtime.AddNode<ValueConditional<byte>>();
            runtime.AddExport(genericConditional);

            genericConditional.Condition.Source = inputBool;

            inputByte.Value = 42;
            inputFloat.Value = 0.42f;

            var overload = runtime.ConnectInput(genericConditional, nameof(genericConditional.OnTrue), inputByte);

            Assert.IsTrue(overload.connected);

            overload = runtime.ConnectInput(genericConditional, nameof(genericConditional.OnFalse), inputFloat);

            Assert.IsTrue(overload.connected);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputFloat.Value, context.Values.Pop<float>());

            inputBool.Value = true;

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputByte.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void ExplicitGenericOverloadMix()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputBool = runtime.AddNode<ValueConstant<bool>>();
            var mix = runtime.AddNode<TestOverloadGeneric<byte>>();
            runtime.AddExport(mix);

            mix.Condition.Source = inputBool;

            inputInt.Value = 42;
            inputFloat.Value = 0.42f;

            var overload = runtime.ConnectInput(mix, nameof(mix.OnFalse), inputInt);

            Assert.IsTrue(overload.connected);

            var newMix = overload.overload.GetSwappedNode(mix);

            overload = runtime.ConnectInput(newMix, nameof(mix.OnTrue), inputFloat);

            Assert.IsTrue(overload.connected);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputInt.Value, context.Values.Pop<float>());

            inputBool.Value = true;

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputFloat.Value, context.Values.Pop<float>());
        }

        [TestMethod]
        public void GenericOverloadWithInvalidInput()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputByte = runtime.AddNode<ValueConstant<byte>>();
            var inputString = runtime.AddNode<ObjectConstant<string>>();
            var box = runtime.AddNode<Box<byte>>();

            runtime.AddExport(box);

            var overload = runtime.ConnectInput(box, nameof(box.Input), inputByte);

            Assert.IsTrue(overload.connected);

            overload = runtime.ConnectInput(box, nameof(box.Input), inputString);

            Assert.IsFalse(overload.connected);
        }

        [TestMethod]
        public void TestOverloadChain()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputByte = runtime.AddNode<ValueConstant<byte>>();
            var inputFloat = runtime.AddNode<ValueConstant<float>>();
            var inputInt = runtime.AddNode<ValueConstant<int>>();
            var intRelay = runtime.AddNode<ValueRelay<int>>();
            var intAdd = runtime.AddNode<TestAddNodeInt>();

            runtime.AddExport(intAdd);

            inputByte.Value = 4;
            inputFloat.Value = 0.42f;
            inputInt.Value = 42;

            intAdd.A.Source = intRelay;
            intAdd.B.Source = inputInt;

            var overload = runtime.ConnectInput(intRelay, nameof(intRelay.Input), inputFloat).overload;

            Assert.AreNotEqual(null, overload);

            var floatRelay = overload.GetSwappedNode(intRelay);
            var floatAdd = overload.GetSwappedNode(intAdd);

            Assert.AreNotEqual(null, floatRelay);
            Assert.AreNotEqual(null, floatAdd);

            Assert.AreEqual(typeof(ValueRelay<float>), floatRelay.GetType());
            Assert.AreEqual(typeof(TestAddNodeFloat), floatAdd.GetType());

            overload = runtime.ConnectInput(floatRelay, nameof(intRelay.Input), inputByte).overload;

            Assert.AreNotEqual(null, overload);

            var byteRelay = overload.GetSwappedNode(floatRelay);
            var newIntAdd = overload.GetSwappedNode(floatAdd);

            Assert.AreNotEqual(null, byteRelay);
            Assert.AreNotEqual(null, newIntAdd);

            Assert.AreEqual(typeof(ValueRelay<byte>), byteRelay.GetType());
            Assert.AreEqual(typeof(TestAddNodeInt), newIntAdd.GetType());

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(inputByte.Value + inputInt.Value, context.Values.Pop<int>());
        }

        [TestMethod]
        public void TestMultiGeneric()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var node = runtime.AddNode<ValueConditional<byte>>();

            var connections = NodeConnections.GetFromNode(node);

            var context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(float), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(int), runtime);

            Assert.IsTrue(context.TryOverload(node, connections).IsSuccess);
            Assert.AreEqual(typeof(ValueConditional<float>), context.GetOverloadedType(node));


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(ushort), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(int), runtime);

            Assert.IsTrue(context.TryOverload(node, connections).IsSuccess);
            Assert.AreEqual(typeof(ValueConditional<int>), context.GetOverloadedType(node));


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(byte), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(sbyte), runtime);

            Assert.IsTrue(context.TryOverload(node, connections).IsSuccess);
            Assert.AreEqual(typeof(ValueConditional<short>), context.GetOverloadedType(node));


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(byte), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(int), runtime);

            Assert.IsTrue(context.TryOverload(node, connections).IsSuccess);
            Assert.AreEqual(typeof(ValueConditional<int>), context.GetOverloadedType(node));


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(ulong), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(int), runtime);

            Assert.IsTrue(context.TryOverload(node, connections).IsSuccess);
            Assert.AreEqual(typeof(ValueConditional<float>), context.GetOverloadedType(node));


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(byte), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(bool), runtime);

            Assert.IsFalse(context.TryOverload(node, connections).IsSuccess);


            context = new NodeOverloadContext(group, runtime);

            connections.SetInput(nameof(node.OnTrue), typeof(bool), runtime);
            connections.SetInput(nameof(node.OnFalse), typeof(string), runtime);

            Assert.IsFalse(context.TryOverload(node, connections).IsSuccess);
        }

        [TestMethod]
        public void OverloadWithLists()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var multiplex = runtime.AddNode<ValueMultiplex<bool>>();
            var demultiplex = runtime.AddNode<ValueDemultiplex<bool>>();
            var index = runtime.AddNode<ValueConstant<int>>();

            var output0 = demultiplex.ValueOutputs.AddOutput();
            var output1 = demultiplex.ValueOutputs.AddOutput();
            var output2 = demultiplex.ValueOutputs.AddOutput();
            var output3 = demultiplex.ValueOutputs.AddOutput();

            index.Value = 2;

            demultiplex.Index.Source = index;
            multiplex.Index.Source = index;

            multiplex.Inputs.AddInput(output0);
            multiplex.Inputs.AddInput(output1);
            multiplex.Inputs.AddInput(output2);
            multiplex.Inputs.AddInput();
            multiplex.Inputs.AddInput(output3);

            runtime.AddExport(multiplex.Output);
            runtime.AddExport(demultiplex.ValueOutputs.GetOutput(0));

            var input = runtime.AddNode<ValueConstant<float>>();
            input.Value = 1.1f;

            var overload = runtime.ConnectInput(demultiplex, nameof(demultiplex.Value), input).overload;

            Assert.AreNotEqual(null, overload);
            Assert.AreEqual(typeof(ValueMultiplex<float>), overload.GetSwappedNode(multiplex).GetType());
            Assert.AreEqual(typeof(ValueDemultiplex<float>), overload.GetSwappedNode(demultiplex).GetType());

            var newMultiplex = overload.GetSwappedNode(multiplex);
            var newDemultiplex = overload.GetSwappedNode(demultiplex);

            Assert.AreEqual(4, newDemultiplex.OutputCount, "Number of outputs needs to be the same");
            Assert.AreEqual(5 + 1, newMultiplex.InputCount, "Multiplex has 5 value inputs (one dummy one) + the index");

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(0f, context.Values.Pop<float>());
            Assert.AreEqual(input.Value, context.Values.Pop<float>());

            var objectInput = runtime.AddNode<ObjectConstant<string>>();
            objectInput.Value = "Test";

            overload = runtime.ConnectInput(newDemultiplex, nameof(demultiplex.Value), objectInput).overload;

            Assert.AreNotEqual(null, overload);
            Assert.AreEqual(typeof(ObjectMultiplex<string>), overload.GetSwappedNode(newMultiplex).GetType());
            Assert.AreEqual(typeof(ObjectDemultiplex<string>), overload.GetSwappedNode(newDemultiplex).GetType());

            runtime.Rebuild();

            runtime.BeginStackFrame(context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(null, context.Objects.Pop<string>());
            Assert.AreEqual(objectInput.Value, context.Objects.Pop<string>());
        }

        [TestMethod]
        public void OverloadWithMultiGenericParams()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var intVar = runtime.AddNode<LocalValue<int>>();
            var floatVar = runtime.AddNode<LocalValue<float>>();
            var write = runtime.AddNode<ValueWrite<ExecutionContext, int>>();
            var intSource = runtime.AddNode<ValueConstant<int>>();

            runtime.AddImpulseImport(write);

            intSource.Value = 42;
            write.Value.Source = intSource;

            runtime.AddExport(floatVar);
            runtime.AddExport(intVar);

            var overload = runtime.SetReference(write, nameof(write.Variable), intVar).overload;

            Assert.AreEqual(null, overload);

            runtime.Rebuild();

            var context = new ExecutionContext();

            runtime.BeginStackFrame(context);
            runtime.ExecuteImpulseImport(0, context);

            overload = runtime.SetReference(write, nameof(write.Variable), floatVar).overload;

            Assert.AreNotEqual(null, overload);

            var writeFloat = overload.GetSwappedNode(write);

            Assert.AreNotEqual(null, writeFloat);
            Assert.AreEqual(typeof(ValueWrite<ExecutionContext, float>), writeFloat.GetType());

            // We can technically rebuild inside of a stack frame, because we haven't
            // added or removed any nodes that would change the stack layout
            runtime.Rebuild();

            runtime.ExecuteImpulseImport(0, context);
            runtime.RunEvaluation(context);
            runtime.EndStackFrame(context);

            Assert.AreEqual(42, context.Values.Pop<int>());
            Assert.AreEqual((float)42, context.Values.Pop<float>());
        }

        [TestMethod]
        public void OverloadWithImpulses()
        {
            // This test is Cyro's fault
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var write0 = runtime.AddNode<ValueWrite<int>>();
            var write1 = runtime.AddNode<ValueWrite<int>>();
            var write2 = runtime.AddNode<ValueWrite<int>>();
            var value = runtime.AddNode<LocalValue<float>>();

            write0.OnWritten.Target = write1;
            write1.OnWritten.Target = write2;

            var result = runtime.SetReference(write1, nameof(write1.Variable), value);

            Assert.IsTrue(result.connected, "The node should properly overload");

            var newWrite = result.overload.GetSwappedNode(write1);

            Assert.IsInstanceOfType(newWrite, typeof(ValueWrite<ExecutionContext, float>));
        }

        [TestMethod]
        public void DeriveSecondGenericArgument()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputValueCollection = runtime.AddNode<ObjectConstant<List<int>>>();
            var inputObjectCollection = runtime.AddNode<ObjectConstant<List<List<int>>>>();
            var foreachNode = runtime.AddNode<ForEachValue<IEnumerable<byte>, byte>>();

            runtime.AddExport(foreachNode.Element);

            var overload = runtime.ConnectInput(foreachNode, nameof(foreachNode.Collection), inputValueCollection).overload;

            Assert.AreNotEqual(null, overload);

            var valueForeachUntyped = overload.GetSwappedNode(foreachNode);

            Assert.AreEqual(typeof(ForEachValue<List<int>, int>), valueForeachUntyped.GetType());

            var valueForeach = (ForEachValue<List<int>, int>)valueForeachUntyped;

            overload = runtime.ConnectInput(valueForeach, nameof(valueForeach.Collection), inputObjectCollection).overload;

            Assert.AreNotEqual(null, overload);

            var objectForeach = overload.GetSwappedNode(valueForeach);

            Assert.AreEqual(typeof(ForEachObject<List<List<int>>, List<int>>), objectForeach.GetType());
        }


        [TestMethod]
        public void DeriveInterfaceGenericArgument()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputCollection = runtime.AddNode<ObjectConstant<IReadOnlyList<BinaryReader>>>();
            var countNode = runtime.AddNode<Count<IList>>();

            runtime.AddExport(countNode);

            var overload = runtime.ConnectInput(countNode, nameof(countNode.Collection), inputCollection).overload;

            Assert.AreNotEqual(null, overload);

            var countUntyped = overload.GetSwappedNode(countNode);

            Assert.AreEqual(typeof(ReadOnlyCount<IReadOnlyList<BinaryReader>, BinaryReader>), countUntyped.GetType());
        }

        [TestMethod]
        public void OverloadManagedStruct()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputCollection = runtime.AddNode<ObjectConstant<IList<ManagedStruct>>>();
            var getNode = runtime.AddNode<GetAtValue<IList<int>, int>>();

            runtime.AddExport(getNode);

            var overload = runtime.ConnectInput(getNode, nameof(getNode.Collection), inputCollection).overload;

            Assert.AreNotEqual(null, overload);

            var getUntyped = overload.GetSwappedNode(getNode);

            // This cannot overload to the GetAtValue, because the ManagedStruct violates the unmanaged constraint
            Assert.AreEqual(typeof(GetAtObject<IList<ManagedStruct>, ManagedStruct>), getUntyped.GetType());
        }

        [TestMethod]
        public void OverloadUnmanagedWithInterface()
        {
            var group = new NodeGroup("Group");
            var runtime = group.AddRuntime<ExecutionRuntime<ExecutionContext>>();

            var inputCollection = runtime.AddNode<ObjectConstant<List<float>>>();
            var sumNode = runtime.AddNode<Sum<IList<int>, int>>();

            runtime.AddExport(sumNode);

            var overload = runtime.ConnectInput(sumNode, nameof(sumNode.Collection), inputCollection).overload;

            Assert.AreNotEqual(null, overload);

            var sumUntyped = overload.GetSwappedNode(sumNode);

            // This cannot overload to the GetAtValue, because the ManagedStruct violates the unmanaged constraint
            Assert.AreEqual(typeof(Sum<List<float>, float>), sumUntyped.GetType());
        }
    }
}
