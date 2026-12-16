using FluentAssertions;
using NetArchTest.Rules;
using System.Reflection;
using Xunit;

namespace Style_Thread.Architecture.Tests
{
    public class CleanArchitectureTests
    {
        private static readonly Assembly DomainAssembly = typeof(Domain.Entities.Product).Assembly;
        private static readonly Assembly ApplicationAssembly = typeof(Application.Interfaces.IApplicationDbcontext).Assembly;
        private static readonly Assembly InfrastructureAssembly = typeof(InfraStructure.Context.ApplicationDbContext).Assembly;
        private static readonly Assembly WebApiAssembly = typeof(WebApi.Program).Assembly;

        [Fact]
        public void Domain_Should_Not_Have_Dependency_On_Application_Infrastructure_Or_WebApi()
        {
            var result = Types.InAssembly(DomainAssembly)
                .ShouldNot()
                .HaveDependencyOnAny("Application", "InfraStructure", "WebApi")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("Domain layer must be completely independent of outer layers.");
        }

        [Fact]
        public void Application_Should_Not_Have_Dependency_On_Infrastructure_Or_WebApi()
        {
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOnAny("InfraStructure", "WebApi")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("Application layer must only depend on Domain, never Infrastructure or WebApi.");
        }

        [Fact]
        public void Infrastructure_Should_Not_Have_Dependency_On_WebApi()
        {
            var result = Types.InAssembly(InfrastructureAssembly)
                .ShouldNot()
                .HaveDependencyOn("WebApi")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("Infrastructure layer must not depend on the WebApi presentation layer.");
        }

        [Fact]
        public void Controllers_Should_Not_Directly_Reference_ApplicationDbContext()
        {
            var result = Types.InAssembly(WebApiAssembly)
                .That()
                .Inherit(typeof(Microsoft.AspNetCore.Mvc.ControllerBase))
                .ShouldNot()
                .HaveDependencyOn("InfraStructure.Context.ApplicationDbContext")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("API controllers must be thin dispatchers and not inject ApplicationDbContext directly.");
        }

        [Fact]
        public void Controllers_Should_Not_Directly_Reference_IApplicationDbContext()
        {
            var result = Types.InAssembly(WebApiAssembly)
                .That()
                .Inherit(typeof(Microsoft.AspNetCore.Mvc.ControllerBase))
                .ShouldNot()
                .HaveDependencyOn("Application.Interfaces.IApplicationDbcontext")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("API controllers must be thin dispatchers and not inject IApplicationDbcontext directly.");
        }

        [Fact]
        public void Handlers_In_Application_Should_Have_Name_Ending_With_Handler()
        {
            var result = Types.InAssembly(ApplicationAssembly)
                .That()
                .ImplementInterface(typeof(MediatR.IRequestHandler<,>))
                .Should()
                .HaveNameEndingWith("Handler")
                .GetResult();

            result.IsSuccessful.Should().BeTrue("All MediatR request handlers should follow the *Handler naming convention.");
        }
    }
}
