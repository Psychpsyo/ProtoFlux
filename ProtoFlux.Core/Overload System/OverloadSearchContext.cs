using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProtoFlux.Core
{
    public class OverloadSearchContext
    {
        static Type[] emptyTypes = new Type[0];

        public NodeConnections Connections { get; private set; }
        public NodeRuntime Runtime { get; private set; }
        public bool AllowMergingGroups { get; private set; }

        Dictionary<Type, Type> genericParameters = null;

        public OverloadSearchContext(NodeConnections connections, NodeRuntime runtime, bool allowMergingGroups)
        {
            Connections = connections;
            Runtime = runtime;
            AllowMergingGroups = allowMergingGroups;
        }

        public Type GetCompatibleNodeType(Type type) => Runtime.GetCompatibleNodeType(type);

        public void BeginNewOverload()
        {
            genericParameters?.Clear();
        }

        public bool CanTargetRuntime(InputMetadataBase input, NodeRuntime targetRuntime)
        {
            if (NodeRuntime.CanTargetRuntime(Runtime, input.CrossRuntime, targetRuntime))
                return true;

            if (AllowMergingGroups && NodeRuntime.AreSameRuntimeTypes(Runtime, targetRuntime))
                return true;

            return false;
        }

        Type FindBaseGenericType(Type target, Type baseType)
        {
            // We reached the top stop searching
            if (target == typeof(object))
                return null;

            if (target.IsGenericType && target.GetGenericTypeDefinition() == baseType)
                return target;

            return FindBaseGenericType(target.BaseType, baseType);
        }

        bool SatisfiesConstraint(Type constraint, Type target)
        {
            if(constraint.ContainsGenericParameters)
            {
                // If it contains generic parameters, split it up and evaluate
                var genericConstraint = constraint.GetGenericTypeDefinition();

                if(genericConstraint.IsInterface)
                {
                    bool IsMatchingInterface(Type i) => i.IsGenericType && i.GetGenericTypeDefinition() == genericConstraint;

                    Type matchingInterface;

                    // Check if the target itself is a matching interface to this constraint
                    if (target.IsInterface && IsMatchingInterface(target))
                        matchingInterface = target;
                    else
                    {
                        // Otherwise check if any of the interfaces the type implements match the constraint and can satisfy it
                        matchingInterface = target.GetInterfaces().FirstOrDefault(IsMatchingInterface);
                    }

                    if(matchingInterface == null)
                        return false;

                    // Match the generic arguments
                    if (!TryMatchGenericArguments(constraint, matchingInterface))
                        return false;
                }
                else
                {
                    // Check if it derives from this generic class
                    var baseGenericType = FindBaseGenericType(target, genericConstraint);

                    if (baseGenericType == null)
                        return false;

                    if (!TryMatchGenericArguments(constraint, baseGenericType))
                        return false;
                }
            }
            else if (!constraint.IsAssignableFrom(target))
                return false;

            // Pass everything
            return true;
        }

        public bool CanAccomodate(Type source, Type target)
        {
            if (source == target)
                return true;

            if (source.IsGenericParameter)
            {
                var attributes = source.GenericParameterAttributes;

                if (attributes.HasFlag(GenericParameterAttributes.DefaultConstructorConstraint) &&
                    (!target.IsValueType && target.GetConstructor(emptyTypes) == null))
                    return false;

                if (attributes.HasFlag(GenericParameterAttributes.ReferenceTypeConstraint) &&
                    target.IsValueType)
                    return false;

                if (attributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint) &&
                    !target.IsValueType)
                    return false;

                if (source.GetCustomAttribute<IsUnmanagedAttribute>() != null &&
                    !target.IsUnmanaged())
                    return false;

                // determine if the target matches the generic parameter constraints
                var constraints = source.GetGenericParameterConstraints();

                foreach (var constraint in constraints)
                {
                    // We can ignore this constraint, because it's specifically handled above already
                    if (constraint == typeof(ValueType))
                        continue;

                    if (!SatisfiesConstraint(constraint, target))
                        return false;
                }

                // passed all the constraints, it's alone. Check it against other types for the corresponding constraint
                if (!UpdateGenericParameter(source, target))
                    return false;

                return true;
            }
            else if (source.ContainsGenericParameters)
            {
                // must deconstruct
                if (source.IsInterface)
                {
                    var genericSource = source.GetGenericTypeDefinition();

                    if(target.IsInterface)
                    {
                        var genericTarget = target.GetGenericTypeDefinition();

                        if (genericTarget == genericSource)
                            return TryMatchGenericArguments(source, target);
                    }

                    foreach (var targetInterface in target.GetInterfaces())
                    {
                        if (!targetInterface.IsGenericType)
                            continue;

                        var genericInterface = targetInterface.GetGenericTypeDefinition();

                        if (genericInterface == genericSource)
                            return TryMatchGenericArguments(source, targetInterface);
                    }
                }
                else if (source.IsClass)
                {
                    var genericSource = source.GetGenericTypeDefinition();

                    // figure out if the target inherits from this class
                    var current = target;

                    while (!current.IsGenericType || current.GetGenericTypeDefinition() != genericSource)
                    {
                        // does not inherit from source type, so cannot be accomodated
                        if (current.BaseType == null)
                            return false;

                        current = current.BaseType;
                    }

                    // match types
                    return TryMatchGenericArguments(source, current);
                }
            }

            var sourcePrimitive = TypeHelper.ClassifyPrimitive(source);

            if (sourcePrimitive != PrimitiveClass.NONE)
            {
                // If the primitive type cannot accomodate another, we can stop
                if (!sourcePrimitive.CanAccomodate(TypeHelper.ClassifyPrimitive(target)))
                    return false;

                // The ranking must be higher in order for the accomodation to work
                var sourceRanking = source.GetPrimitiveRanking();
                var targetRanking = target.GetPrimitiveRanking();

                return sourceRanking > targetRanking;
            }

            return false;
        }

        bool TryMatchGenericArguments(Type source, Type target)
        {
            // found the right interface, now match the types
            var sourceArgs = source.GetGenericArguments();
            var targetArgs = target.GetGenericArguments();

            for (int i = 0; i < sourceArgs.Length; i++)
            {
                var sourceArg = sourceArgs[i];
                var targetArg = targetArgs[i];

                // they're already the same, just ignore
                if (sourceArg == targetArg)
                    continue;

                if (!CanAccomodate(sourceArg, targetArg))
                    return false;
            }

            // passed all types, can be accomodated
            return true;
        }

        public bool UpdateGenericParameter(Type generic, Type newType)
        {
            if (genericParameters == null)
                genericParameters = new Dictionary<Type, Type>();

            if (genericParameters.TryGetValue(generic, out var currentType))
            {
                // if types mismatch, check if they can accomodate one other
                if (currentType != newType && !CanAccomodate(currentType, newType))
                {
                    if (CanAccomodate(newType, currentType))
                        genericParameters[generic] = newType;
                    else
                    {
                        // try combine the types
                        var combined = TypeHelper.CombineTypes(newType, currentType);

                        if (combined != null)
                            genericParameters[generic] = combined;
                        else
                        {
                            // cannot combine, fail the search
                            genericParameters = null;
                            return false;
                        }
                    }
                }
            }
            else
                genericParameters.Add(generic, newType);

            return true;
        }

        public Type InstanceType(Type type, Type currentType)
        {
            if (genericParameters == null || genericParameters.Count == 0)
                return type;

            var arguments = type.GetGenericArguments();
            var parameters = new Type[arguments.Length];

            Type[] currentArgs = null;

            if(currentType.IsGenericType)
            {
                currentArgs = currentType.GetGenericArguments();

                // TODO!!! What if the length mismatches? Map between the two somehow? 
                if (currentArgs.Length != arguments.Length)
                    currentArgs = null;
            }

            for (int i = 0; i < arguments.Length; i++)
            {
                // it's already instantiated
                if (!arguments[i].IsGenericParameter)
                    parameters[i] = arguments[i];
                else if (genericParameters.TryGetValue(arguments[i], out var paramType))
                {
                    // If the parameter is an interface in the current one, match the interface with the param type
                    // This will ensure that if previously it was node inteface (e.g. IVariable<,>), the new generic parameter
                    // will be the same interface from the new type
                    if(currentArgs != null)
                    {
                        var current = currentArgs[i];

                        if (current.IsInterface && current.GetCustomAttribute<PreserveInterfaceOnOverloadAttribute>() != null)
                        {
                            // try to match the interfaces in the new type
                            foreach (var @interface in paramType.GetInterfaces())
                            {
                                if (@interface.Name == current.Name)
                                {
                                    paramType = @interface;
                                    break;
                                }
                            }
                        }
                    }

                    parameters[i] = paramType;
                }
                else
                {
                    // it's ambiguous, cannot determine final type
                    parameters = null;
                    break;
                }
            }

            if (parameters == null)
                return null;

            if (!type.IsGenericTypeDefinition)
                type = type.GetGenericTypeDefinition();

            var genericType = type.MakeGenericType(parameters);

            var validationMethod = genericType.GetProperty("IsValidGenericType", 
                BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);

            if (validationMethod != null && validationMethod.GetValue(null) is false)
                return null;

            return genericType;
        }
    }
}
