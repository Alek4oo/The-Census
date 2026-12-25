using System.Runtime.CompilerServices;

// Lets the tests call internal members such as SimClock.AdvanceDay.
[assembly: InternalsVisibleTo("Census.Core.Tests")]
