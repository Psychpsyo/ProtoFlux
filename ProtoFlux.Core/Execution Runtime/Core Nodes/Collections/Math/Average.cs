using ProtoFlux.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace ProtoFlux.Runtimes.Execution.Nodes.Collections.Math
{
    [NodeCategory("Collections/Average")]
    [NodeName("Avg")]
    [NodeOverload("Core.Collections.Math.Avg")]
    public class Avg<TCollection, TValue> : ValueFunctionNode<ExecutionContext, TValue>
        where TValue : unmanaged, INumber<TValue>
        where TCollection : IEnumerable<TValue>
    {
        public ObjectArgument<TCollection> Collection;

        protected override TValue Compute(ExecutionContext context)
        {
            var values = Collection.ReadObject(context);

            if (values == null)
                return default;

            // TODO!!! Optimized versions for common types? Use LINQ Sum?
            // Linq Sum method doesn't seem to work with INumber types right now
            var sum = TValue.Zero;
            int count = 0;

            foreach (var v in values)
            {
                sum += v;
                count++;
            }

            return sum / TValue.CreateChecked(count);
        }
    }
}
