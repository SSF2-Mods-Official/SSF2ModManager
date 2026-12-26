using Xunit;

// Several tests mutate shared static hooks (StartProcess) or sweep Temp\ssf2mm-* folders;
// disable cross-collection parallelization so CI runs are 100% deterministic.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
