using ProtoFlux.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace ProtoFlux.Runtimes.Execution.Nodes.Collections.Math
{
    [NodeCategory("Collections/Math")]
    [NodeName("Min")]
    [NodeOverload("Core.Collections.Math.Min")]
    public class Min<TCollection, TValue> : ValueFunctionNode<ExecutionContext, TValue>
        where TValue : unmanaged, INumber<TValue>
        where TCollection : IEnumerable<TValue>
    {
        public ObjectArgument<TCollection> Collection;

        protected override TValue Compute(ExecutionContext context)
        {
            var values = Collection.ReadObject(context);

            if (values == null)
                return default;

            // TODO!!! Optimized versions for common types? Use LINQ Min?
            // Linq Min method doesn't seem to work with INumber types right now
            TValue? min = null;

            foreach (var v in values)
            {
                if (min == null)
                    min = v;
                else
                    min = TValue.Min(min.Value, v);
            }

            return min ?? default;
        }
    }
}
