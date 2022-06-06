AppDynamics .NET Core micro agent for Windows

Pre-requisites
   1. Access to an AppDynamics controller

Instructions for Installation:
   1. Install the NuGet package into the .NET Core solution
   2. Set the following environment variables for the .NET Core process:
        CORECLR_ENABLE_PROFILING=1
        CORECLR_PROFILER={39AEABC1-56A5-405F-B8E7-C3668490DB4A}
        CORECLR_PROFILER_PATH_32=absolute_path_to\AppDynamics.Profiler_x86.dll
        CORECLR_PROFILER_PATH_64=absolute_path_to\AppDynamics.Profiler_x64.dll
   3. Update the AppDynamicsConfig.json file with the AppDynamics Controller information
   4. Deploy the application

Detailed instructions are provided in the AppDynamics documentation