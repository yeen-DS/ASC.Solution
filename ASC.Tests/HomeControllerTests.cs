using ASC.Tests.TestUtilities;
using ASC.Web.Configuration;
using ASC.Web.Controllers;
using ASC.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;
using ASC.Utilities;

namespace ASC.Tests
{
    public class HomeControllerTests
    {
        private readonly Mock<IOptions<ApplicationSettings>> optionsMock;
        private readonly Mock<HttpContext> mockHttpContext;
        private readonly Mock<IEmailSender> emailSenderMock;

        public HomeControllerTests()
        {
            optionsMock = new Mock<IOptions<ApplicationSettings>>();
            emailSenderMock = new Mock<IEmailSender>();

            mockHttpContext = new Mock<HttpContext>();
            mockHttpContext.Setup(p => p.Session).Returns(new FakeSession());

            optionsMock.Setup(ap => ap.Value).Returns(new ApplicationSettings
            {
                ApplicationTitle = "ASC"
            });
        }

        private HomeController GetController()
        {
            var controller = new HomeController(optionsMock.Object, emailSenderMock.Object);

            controller.ControllerContext = new ControllerContext()
            {
                HttpContext = mockHttpContext.Object
            };

            return controller;
        }

        [Fact]
        public void HomeController_Index_View_Test()
        {
            var controller = GetController();

            Assert.IsType<ViewResult>(controller.Index());
        }

        [Fact]
        public void HomeController_Index_NoModel_Test()
        {
            var controller = GetController();

            var result = controller.Index() as ViewResult;

            Assert.Null(result?.Model);
        }

        [Fact]
        public void HomeController_Index_Validation_Test()
        {
            var controller = GetController();

            var result = controller.Index() as ViewResult;

            Assert.Equal(0, result?.ViewData.ModelState.ErrorCount);
        }

        [Fact]
        public void HomeController_Index_Session_Test()
        {
            var controller = GetController();

            controller.Index();

            var data = controller.HttpContext.Session
                .GetSession<ApplicationSettings>("Test");

            Assert.NotNull(data);
            Assert.Equal("ASC", data.ApplicationTitle);
        }
    }
}