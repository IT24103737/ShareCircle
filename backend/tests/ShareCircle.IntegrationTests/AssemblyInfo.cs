using Xunit;

// Prevent concurrent integration tests from applying
// migrations to the same PostgreSQL test database.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
