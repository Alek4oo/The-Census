using System;
using System.Collections.Generic;

namespace Census.Core.Data
{
    /// <summary>Thrown when a data file is wrong. Lists every problem found, not only the first.</summary>
    public sealed class DataValidationException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public DataValidationException(string fileName, IReadOnlyList<string> errors)
            : base($"{fileName} has {errors.Count} error(s):\n- " + string.Join("\n- ", errors))
        {
            Errors = errors;
        }
    }
}
