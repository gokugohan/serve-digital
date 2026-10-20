using Xunit;

// Disable parallel test execution within the integration test assembly
// because tests run against a real, shared PostgreSQL database.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
