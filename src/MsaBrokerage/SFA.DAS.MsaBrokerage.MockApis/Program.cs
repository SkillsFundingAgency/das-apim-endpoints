using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using WireMock.Server;

namespace SFA.DAS.MsaBrokerage.MockApis;

[ExcludeFromCodeCoverage]
public static class Program
{
    private const int PortCandidateApi = 59031;

    private static WireMockServer _fakeCandidateApi;

    public static void Main(string[] args)
    {
        if (args.Contains("--h"))
        {
            Console.WriteLine("Optional parameters (!candidate) will exclude the fake APIs (candidate, vacancies and courses all run on one port)");
            Console.WriteLine("examples:");
            Console.WriteLine("SFA.DAS.MsaBrokerage.MockApis --h           <-- shows this page");
            Console.WriteLine("SFA.DAS.MsaBrokerage.MockApis !candidate    <-- excludes fake candidate account api");
            return;
        }

        try
        {
            if (!args.Contains("!candidate", StringComparer.CurrentCultureIgnoreCase))
            {
                _fakeCandidateApi = CandidateInnerApiBuilder.Create(PortCandidateApi)
                    .WithPing()
                    .WithPagedCandidates()
                    .WithCandidate()
                    .WithCandidateApplications()
                    .WithPagedApplications()
                    .WithLiveVacancies()
                    .WithClosedVacancies()
                    .WithCourseLookups()
                    .Build();
            }

            Console.WriteLine("Please RETURN to stop server");
            Console.ReadLine();
        }
        finally
        {
            _fakeCandidateApi?.Stop();
            _fakeCandidateApi?.Dispose();
        }
    }
}
