using BuffLibrary.Core;

namespace BuffLibrary.Tests;

/// <summary>
/// Base class for buff tests using instance-based BuffContext.
/// Provides automatic setup and cleanup of test-isolated buff registries.
/// </summary>
public abstract class BuffTestBase
{
    /// <summary>The buff context for this test.</summary>
    protected BuffContext Context { get; }

    /// <summary>
    /// Initializes a new test instance with a fresh BuffContext.
    /// This ensures each test is isolated and doesn't share registry state with other tests.
    /// </summary>
    protected BuffTestBase()
    {
        Context = new BuffContext();
        ConfigurePropagation();
    }

    /// <summary>
    /// Configures propagation paths for this test.
    /// Override this method to customize propagation behavior for specific tests.
    /// </summary>
    protected virtual void ConfigurePropagation()
    {
        // Default configuration with propagation paths disabled
        // Tests that need propagation should override this method
    }
}


