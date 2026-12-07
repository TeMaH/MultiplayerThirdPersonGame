using System.Runtime.CompilerServices;

// Lets EditMode tests reach internal members of the Game assembly.
[assembly: InternalsVisibleTo("Game.Tests.EditMode")]
