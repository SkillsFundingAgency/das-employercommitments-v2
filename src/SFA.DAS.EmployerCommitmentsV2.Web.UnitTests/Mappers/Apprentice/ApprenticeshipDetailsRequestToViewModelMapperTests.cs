using System.Text.RegularExpressions;
using FluentAssertions;
using SFA.DAS.CommitmentsV2.Api.Client;
using SFA.DAS.CommitmentsV2.Api.Types.Responses;
using SFA.DAS.CommitmentsV2.Shared.Extensions;
using SFA.DAS.CommitmentsV2.Types;
using SFA.DAS.Employer.Shared.UI;
using SFA.DAS.EmployerCommitmentsV2.Contracts;
using SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses;
using SFA.DAS.EmployerCommitmentsV2.Web.Mappers.Apprentice;
using SFA.DAS.EmployerCommitmentsV2.Web.Models.Apprentice;
using SFA.DAS.Encoding;
using static SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses.GetManageApprenticeshipDetailsResponse;
using static SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses.GetManageApprenticeshipDetailsResponse.GetApprenticeshipUpdateResponse;
using static SFA.DAS.EmployerCommitmentsV2.Services.Approvals.Responses.GetManageApprenticeshipDetailsResponse.GetPriceEpisodeResponse;
using LearningType = SFA.DAS.Common.Domain.Types.LearningType;

namespace SFA.DAS.EmployerCommitmentsV2.Web.UnitTests.Mappers.Apprentice
{
    public class ApprenticeshipDetailsRequestToViewModelMapperTests
    {
        private Fixture autoFixture = new();
        private Mock<ICommitmentsApiClient> _mockCommitmentsApiClient;
        private Mock<IApprovalsApiClient> _approvalsApiClient;
        private Mock<IEncodingService> _mockEncodingService;
        private GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse _apprenticeshipResponse;
        private GetApprenticeshipOverlappingTrainingDateResponse _overlappingTrainingDateRequestResponce;

        private GetTrainingProgrammeResponse _getTrainingProgrammeByStandardUId;
        private GetNewerTrainingProgrammeVersionsResponse _newerTrainingProgrammeVersionsResponse;
        private GetTrainingProgrammeResponse _getTrainingProgrammeResponse;
        private GetChangeOfProviderChainResponse _changeOfProviderChainReponse;
        private ApprenticeshipDetailsRequest _request;
        private ApprenticeshipDetailsRequestToViewModelMapper _mapper;
        public GetManageApprenticeshipDetailsResponse GetManageApprenticeshipDetailsResponse;

        private const long ApprenticeshipIdFirst = 456;
        private const long ApprenticeshipIdMiddle = 356;
        private const long ApprenticeshipIdLast = 256;
        private const string ApprenticeshipEmail = "a@a.com";
        private const string MockUrlBuilderEnvironment = "unit-tests";

        private GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse _apprenticeshipDetailsResponse;

        [Test]
        public async Task ApprenticeshipUnitVersionDoesNotUseStandardVersionLookup()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType = LearningType.ApprenticeshipUnit;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.StandardUId = "AU0001_1.0";
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Version = "1.0";

            var result = await _mapper.Map(_request);

            result.Version.Should().Be("1.0");
            result.HasNewerVersions.Should().BeFalse();
            _mockCommitmentsApiClient.Verify(x => x.GetTrainingProgrammeVersionByStandardUId("AU0001_1.0", It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task HiringPaymentStatus_IsMapped()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.HiringPaymentStatus = 4;

            var result = await _mapper.Map(_request);

            result.HiringPaymentStatus.Should().Be(4);
        }

        [Test]
        public async Task WithdrawnPreInstalmentStatus_IsAvailableToViewModel()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.HiringPaymentStatus = 1;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.StopDate = DateTime.UtcNow;

            var result = await _mapper.Map(_request);

            result.HiringPaymentStatus.Should().Be(1);
            result.ApprenticeshipStatus.Should().Be(ApprenticeshipStatus.Stopped);
            result.StopDate.Should().NotBeNull();
            result.HiringPaymentStatusDescription.Should().Be("Not eligible: apprentice withdrawn");
        }

        [Test]
        public async Task WithdrawnPostInstalmentStatus_UsesExistingDescription()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.HiringPaymentStatus = 4;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.StopDate = DateTime.UtcNow;

            var result = await _mapper.Map(_request);

            result.HiringPaymentStatusDescription.Should().Be("Eligible for first payment");
        }

        [Test]
        public async Task NullHiringPaymentStatus_IsMapped()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.HiringPaymentStatus = null;

            var result = await _mapper.Map(_request);

            result.HiringPaymentStatus.Should().BeNull();
        }

        [SetUp]
        public void SetUp()
        {
            //Arrange
            _request = autoFixture.Build<ApprenticeshipDetailsRequest>()
                .With(x => x.AccountHashedId, $"A123")
                .With(x => x.ApprenticeshipHashedId, $"A{ApprenticeshipIdFirst}")
                .Create();

            _apprenticeshipResponse = autoFixture.Build<GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse>()
                .With(x => x.Id, ApprenticeshipIdFirst)
                .With(x => x.CourseCode, "123")
                .With(x => x.StandardUId, "ST0001_1.0")
                .With(x => x.Version, "1.0")
                .With(x => x.DateOfBirth, autoFixture.Create<DateTime>())
                .With(x => x.LearningType, LearningType.Apprenticeship)
                .Create();

            var trainingProgrammeByStandardUId = autoFixture.Build<TrainingProgramme>()
                .With(x => x.CourseCode, _apprenticeshipResponse.CourseCode)
                .With(x => x.StandardUId, "ST0001_1.0")
                .With(x => x.Version, "1.0")
                .With(x => x.ProgrammeType, ProgrammeType.Standard)
                .Create();

            _getTrainingProgrammeByStandardUId = new GetTrainingProgrammeResponse
            {
                TrainingProgramme = trainingProgrammeByStandardUId
            };

            var framework = autoFixture.Build<TrainingProgramme>()
                .Without(x => x.Version)
                .Without(x => x.StandardUId)
                .With(x => x.CourseCode, "1-2-3")
                .Create();

            _getTrainingProgrammeResponse = new GetTrainingProgrammeResponse
            {
                TrainingProgramme = framework
            };

            var trainingProgrammeVersions = autoFixture.Build<TrainingProgramme>().CreateMany(2).ToList();
            trainingProgrammeVersions[0].Version = "1.1";
            trainingProgrammeVersions[1].Version = "1.2";

            _newerTrainingProgrammeVersionsResponse = autoFixture.Build<GetNewerTrainingProgrammeVersionsResponse>()
                .With(x => x.NewerVersions, trainingProgrammeVersions).Create();

            _changeOfProviderChainReponse = autoFixture.Build<GetChangeOfProviderChainResponse>().Create();

            _mockCommitmentsApiClient = new Mock<ICommitmentsApiClient>();
            _mockCommitmentsApiClient.Setup(t => t.GetNewerTrainingProgrammeVersions(It.IsAny<string>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(_newerTrainingProgrammeVersionsResponse);
            _mockCommitmentsApiClient.Setup(t => t.GetChangeOfProviderChain(It.IsAny<long>(), CancellationToken.None))
                .ReturnsAsync(_changeOfProviderChainReponse);
            _mockCommitmentsApiClient.Setup(c => c.GetTrainingProgrammeVersionByStandardUId(It.IsAny<string>(), CancellationToken.None))
                .ReturnsAsync(_getTrainingProgrammeByStandardUId);
            _mockCommitmentsApiClient.Setup(c => c.GetTrainingProgramme(It.IsAny<string>(), CancellationToken.None))
                .ReturnsAsync(_getTrainingProgrammeResponse);

            _mockEncodingService = new Mock<IEncodingService>();
            _mockEncodingService.Setup(t => t.Encode(It.IsAny<long>(), It.IsAny<EncodingType>()))
                .Returns((long value, EncodingType encodingType) => $"A{value}");
            _mockEncodingService.Setup(t => t.Decode(It.IsAny<string>(), It.IsAny<EncodingType>()))
                .Returns((string value, EncodingType encodingType) => long.Parse(Regex.Replace(value, "[A-Za-z ]", "")));

            _apprenticeshipDetailsResponse = autoFixture.Build<GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse>()
                .With(x => x.LearningType, LearningType.Apprenticeship).Create();

            _approvalsApiClient = new Mock<IApprovalsApiClient>();

            GetManageApprenticeshipDetailsResponse = autoFixture.Build<GetManageApprenticeshipDetailsResponse>()
               .With(x => x.HasMultipleDeliveryModelOptions, false)
               .With(x => x.Apprenticeship, _apprenticeshipResponse)
               .With(x => x.ApprenticeshipUpdates)
               .With(x => x.ChangeOfPartyRequests)
               .With(x => x.PriceEpisodes, new List<PriceEpisode> { new() { Cost = 1000, TrainingPrice = 900, EndPointAssessmentPrice = 100, FromDate = DateTime.Now.AddMonths(-1) } })
               .With(x => x.ChangeOfProviderChain)
               .With(x => x.DataLocks)
               .With(x => x.OverlappingTrainingDateRequest)
               .Create();

            _approvalsApiClient.Setup(x =>
                    x.GetManageApprenticeshipDetails(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(GetManageApprenticeshipDetailsResponse);

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());
        }

       
        [Test]
        [Ignore("Needs to be reviewed (fails randomly), but ignore for now")]
        public async Task HasNewerVersionsIsMappedCorrectly()
        {
            var result = await _mapper.Map(_request);

            result.HasNewerVersions.Should().BeTrue();
        }

        [Test]
        public async Task HashedApprenticeshipId_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(_request.ApprenticeshipHashedId, Is.EqualTo(result.HashedApprenticeshipId));
        }

        [Test]
        public async Task AccountHashedId_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(_request.AccountHashedId, Is.EqualTo(result.AccountHashedId));
        }

        [Test]
        public async Task ApprenticeName_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.FirstName + " " + GetManageApprenticeshipDetailsResponse.Apprenticeship.LastName, Is.EqualTo(result.ApprenticeName));
        }

        [Test]
        public async Task ULN_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.Uln, Is.EqualTo(result.ULN));
        }

        [Test]
        public async Task DateOfBirth_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.DateOfBirth, Is.EqualTo(result.DateOfBirth));
        }

        [Test]
        public async Task StartDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.StartDate, Is.EqualTo(result.StartDate));
        }

        [Test]
        public async Task EndDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.EndDate, Is.EqualTo(result.EndDate));
        }

        [Test]
        public async Task StopDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.StopDate, Is.EqualTo(result.StopDate));
        }

        [Test]
        public async Task CanResendInvitationLink_IsFalse_WhenStopped()
        {
            //Act
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(result.CanResendInvitation, Is.False);
        }

        [Test]
        public async Task PauseDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.PauseDate, Is.EqualTo(result.PauseDate));
        }

        [Test]
        public async Task CompletionDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.CompletionDate, Is.EqualTo(result.CompletionDate));
        }

        [Test]
        public async Task TrainingName_IsMapped()
        {
            //Arrange
            var expectedVersion = _getTrainingProgrammeByStandardUId.TrainingProgramme;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expectedVersion.Name, Is.EqualTo(result.TrainingName));
        }

        [Test]
        public async Task GetNewerTrainingVersionProgramme_IsNeverCalledForApprenticeshipUnit()
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType = LearningType.ApprenticeshipUnit;

            //Act
            var result = await _mapper.Map(_request);

            _mockCommitmentsApiClient.Verify(t => t.GetNewerTrainingProgrammeVersions(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task Option_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.Option, Is.EqualTo(result.Option));
        }

        [Test]
        public async Task Cost_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            GetManageApprenticeshipDetailsResponse.PriceEpisodes.FirstOrDefault().Cost.Should().Be(result.Cost);
        }

        [Test]
        public async Task TrainingPrice_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            GetManageApprenticeshipDetailsResponse.PriceEpisodes.FirstOrDefault().TrainingPrice.Should().Be(result.TrainingPrice);
        }

        [Test]
        public async Task EpoaPrice_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            GetManageApprenticeshipDetailsResponse.PriceEpisodes.FirstOrDefault().EndPointAssessmentPrice.Should().Be(result.EndPointAssessmentPrice);
        }

        [TestCase(DeliveryModel.PortableFlexiJob, DeliveryModel.PortableFlexiJob)]
        public async Task DeliveryModel_IsMapped(DeliveryModel dm, DeliveryModel expected)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.DeliveryModel = dm;
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expected, Is.EqualTo(result.DeliveryModel));
        }

        [Test]
        public async Task EmploymentEndDate_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.EmploymentEndDate, Is.EqualTo(result.EmploymentEndDate));
        }

        [Test]
        public async Task EmploymentPrice_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.EmploymentPrice, Is.EqualTo(result.EmploymentPrice));
        }

        [TestCase(ApprenticeshipStatus.Live, "Live")]
        [TestCase(ApprenticeshipStatus.Paused, "Paused")]
        [TestCase(ApprenticeshipStatus.WaitingToStart, "Waiting to start")]
        [TestCase(ApprenticeshipStatus.Stopped, "Stopped")]
        [TestCase(ApprenticeshipStatus.Completed, "Completed")]
        public async Task StatusText_IsMapped(ApprenticeshipStatus status, string statusText)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = status;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(statusText, Is.EqualTo(result.ApprenticeshipStatus.GetDescription()));
        }

        [Test]
        public async Task LearningType_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.LearningType.Should().Be(GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType);
        }

        [Test]
        public async Task ProviderName_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.ProviderName, Is.EqualTo(result.ProviderName));
        }

        [Test]
        [NonParallelizable]
        public async Task PendingChanges_IsMapped()
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.ApprenticeshipUpdates = new List<ApprenticeshipUpdate>
            {
                new()
                {
                    OriginatingParty = Party.Provider
                }
            };

            //Act
            foreach (var update in GetManageApprenticeshipDetailsResponse.ApprenticeshipUpdates)
            {
                update.OriginatingParty = Party.Provider;
            };

            var result = await _mapper.Map(_request);

            result.PendingChanges.Should().Be(PendingChanges.ReadyForApproval);
        }

        [Test]
        public async Task EmployerReference_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.EmployerReference, Is.EqualTo(result.EmployerReference));
        }

        [Test]
        public async Task CohortReference_IsMapped()
        {
            //Arrange
            var CohortReference = string.Empty;
            _mockEncodingService
              .Setup(service => service.Encode(GetManageApprenticeshipDetailsResponse.Apprenticeship.CohortId, EncodingType.CohortReference))
              .Returns(CohortReference);

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(CohortReference, Is.EqualTo(result.CohortReference));
        }

        [TestCase(DataLockErrorCode.Dlock03, false)]
        [TestCase(DataLockErrorCode.Dlock04, false)]
        [TestCase(DataLockErrorCode.Dlock05, false)]
        [TestCase(DataLockErrorCode.Dlock06, false)]
        public async Task EnableEdit_HasDataLockCourseChangeTriaged_IsMapped(DataLockErrorCode dataLockErrorCode, bool expectedTriageOption)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.ApprenticeshipUpdates = new List<ApprenticeshipUpdate>
            {
                new()
                {
                    OriginatingParty = Party.None
                }
            };
            GetManageApprenticeshipDetailsResponse.DataLocks = new List<GetDataLockResponse.DataLock>
            { new()
                {
                    Id = 1,
                    TriageStatus = TriageStatus.Restart,
                    DataLockStatus = Status.Fail,
                    IsResolved = false,
                    ErrorCode = dataLockErrorCode
                },
            };

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expectedTriageOption, Is.EqualTo(result.EnableEdit));
        }

        [TestCase(DataLockErrorCode.Dlock07, false)]
        public async Task EnableEdit_HasDataLockPriceTriaged_IsMapped(DataLockErrorCode dataLockErrorCode, bool expectedTriageOption)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.ApprenticeshipUpdates = new List<ApprenticeshipUpdate>
            {
                new()
                {
                    OriginatingParty = Party.None
                }
            };
            GetManageApprenticeshipDetailsResponse.DataLocks = new List<GetDataLockResponse.DataLock>
            { new()
                {
                    Id = 1,
                    TriageStatus = TriageStatus.Change,
                    DataLockStatus = Status.Fail,
                    IsResolved = false,
                    ErrorCode = dataLockErrorCode
                },
            };

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expectedTriageOption, Is.EqualTo(result.EnableEdit));
        }

        [TestCase(DataLockErrorCode.Dlock03, false)]
        [TestCase(DataLockErrorCode.Dlock04, false)]
        [TestCase(DataLockErrorCode.Dlock05, false)]
        [TestCase(DataLockErrorCode.Dlock06, false)]
        [TestCase(DataLockErrorCode.Dlock07, false)]
        public async Task DataLock_TriageStatus_Mapped(DataLockErrorCode dataLockErrorCode, bool expectedTriageOption)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.DataLocks = new List<GetDataLockResponse.DataLock>
            { new()
                {
                    Id = 1,
                    TriageStatus = TriageStatus.Change,
                    DataLockStatus = Status.Fail,
                    IsResolved = false,
                    ErrorCode = dataLockErrorCode
                },
            };

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expectedTriageOption, Is.EqualTo(result.EnableEdit));
        }

        [TestCase(ApprenticeshipStatus.Live, true)]
        [TestCase(ApprenticeshipStatus.Paused, true)]
        [TestCase(ApprenticeshipStatus.WaitingToStart, true)]
        [TestCase(ApprenticeshipStatus.Stopped, false)]
        [TestCase(ApprenticeshipStatus.Completed, false)]
        public async Task CanEditStatus_IsMapped(ApprenticeshipStatus status, bool expectedCanEditStatus)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = status;

            var result = await _mapper.Map(_request);

            result.CanEditStatus.Should().Be(expectedCanEditStatus);
        }

        [TestCase(ApprenticeshipStatus.Live)]
        [TestCase(ApprenticeshipStatus.Paused)]
        [TestCase(ApprenticeshipStatus.WaitingToStart)]
        [TestCase(ApprenticeshipStatus.Stopped)]
        [TestCase(ApprenticeshipStatus.Completed)]
        public async Task CanEditStatus_IsFalse_For_ApprenticeshipUnit(ApprenticeshipStatus status)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = status;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType = LearningType.ApprenticeshipUnit;

            var result = await _mapper.Map(_request);

            result.CanEditStatus.Should().BeFalse();
        }

        [TestCase(LearningType.Apprenticeship)]
        [TestCase(LearningType.FoundationApprenticeship)]
        public async Task CanEditStatus_IsTrue_For_NonApprenticeshipUnit_When_Live(LearningType learningType)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Live;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType = learningType;

            var result = await _mapper.Map(_request);

            result.CanEditStatus.Should().BeTrue();
        }

        [Test]
        public async Task FreezeStatus_IsMappedFromPaymentsStatus()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Live;
            GetManageApprenticeshipDetailsResponse.PaymentsStatus = new GetManageApprenticeshipDetailsResponse.PaymentsStatusResponse
            {
                FreezeStatus = true
            };

            var result = await _mapper.Map(_request);

            result.FreezeStatus.Should().BeTrue();
            result.CanChangePayments.Should().BeTrue();
        }

        [Test]
        public async Task CanChangePayments_IsFalseWhenApprenticeshipIsNotLiveAndNotFrozen()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Paused;
            GetManageApprenticeshipDetailsResponse.PaymentsStatus = new GetManageApprenticeshipDetailsResponse.PaymentsStatusResponse
            {
                FreezeStatus = false
            };

            var result = await _mapper.Map(_request);

            result.CanChangePayments.Should().BeFalse();
        }

        [Test]
        public async Task CanChangePayments_IsTrueWhenApprenticeshipIsStoppedAndFrozen()
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            GetManageApprenticeshipDetailsResponse.PaymentsStatus = new GetManageApprenticeshipDetailsResponse.PaymentsStatusResponse
            {
                FreezeStatus = true
            };

            var result = await _mapper.Map(_request);

            result.CanChangePayments.Should().BeTrue();
        }

        [Test]
        public async Task ThenEmploymentStatusIsBlank_WhenNoEmployerVerificationStatus()
        {
            //Arrange
            WithEmployerVerificationStatus(null, null);

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().BeNullOrEmpty();
        }

        [Test]
        public async Task ThenEmploymentStatusIsBlank_WhenStatusPending()
        {
            //Arrange
            WithEmployerVerificationStatus(0, null);

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().BeNullOrEmpty();
        }

        [Test]
        public async Task ThenEmploymentStatusIsEmployed_WhenStatusPassed()
        {
            //Arrange
            WithEmployerVerificationStatus(2, null); // Passed

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Employed");
        }

        [Test]
        public async Task ThenEmploymentStatusIsNotEmployed_WhenStatusFailed()
        {
            //Arrange
            WithEmployerVerificationStatus(3, null);

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Not employed");
        }

        [Test]
        public async Task ThenEmploymentStatusIsNotVerifiedPayeAndNino_WhenErrorNinoAndPAYENotFound()
        {
            //Arrange
            WithEmployerVerificationStatus(4, "NinoAndPAYENotFound");

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Not verified - missing PAYE scheme and invalid NINO");
        }

        [Test]
        public async Task ThenEmploymentStatusIsNotVerifiedNoPaye_WhenErrorPayeNotFound()
        {
            //Arrange
            WithEmployerVerificationStatus(4, "PAYENotFound");

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Not verified - missing PAYE scheme");
        }

        [Test]
        public async Task ThenEmploymentStatusIsNotVerifiedNino_WhenErrorNinoNotes()
        {
            //Arrange
            WithEmployerVerificationStatus(4, "NinoFailure");

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Not Verified - missing or invalid NINO");
        }

        [Test]
        public async Task ThenEmploymentStatusIsNotVerified_WhenErrorHmrcFailure()
        {
            //Arrange
            WithEmployerVerificationStatus(4, "HmrcFailure");

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.EmploymentStatus.Should().Be("Not Verified");
        }

        [Test]
        public async Task EndpointAssessorName_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.EndpointAssessorName, Is.EqualTo(result.EndpointAssessorName));
        }

        [Test]
        public async Task TrainingType_IsMapped()
        {
            //Arrange
            var expectedVersion = _getTrainingProgrammeByStandardUId.TrainingProgramme;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expectedVersion.ProgrammeType, Is.EqualTo(result.TrainingType));
        }

        [TestCase(ChangeOfPartyRequestStatus.Approved, false)]
        [TestCase(ChangeOfPartyRequestStatus.Rejected, false)]
        [TestCase(ChangeOfPartyRequestStatus.Withdrawn, false)]
        [TestCase(ChangeOfPartyRequestStatus.Pending, true)]
        public async Task HasPendingChangeOfProviderRequest_IsMapped(ChangeOfPartyRequestStatus changeOfPartyRequestStatus, bool pendingChangeRequest)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.ChangeOfPartyRequests = new List<GetChangeOfPartyRequestResponse.ChangeOfPartyRequest>
            {
                new()
                {
                    Id = 1,
                    ChangeOfPartyType = ChangeOfPartyRequestType.ChangeProvider,
                    OriginatingParty = Party.Employer,
                    Status = changeOfPartyRequestStatus,
                    WithParty = Party.Provider
                }
            };

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(pendingChangeRequest, Is.EqualTo(result.HasPendingChangeOfProviderRequest));
        }

        [TestCase(12345, false)]
        [TestCase(null, true)]
        public async Task ShowChangeTrainingProviderLink_IsMapped_When_HasContinuation(long? continuedBy, bool expected)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.ContinuedById = continuedBy;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.DeliveryModel = DeliveryModel.Regular;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expected, Is.EqualTo(result.ShowChangeTrainingProviderLink));
        }

        [TestCase(ApprenticeshipStatus.Stopped, true)]
        [TestCase(ApprenticeshipStatus.Paused, true)]
        [TestCase(ApprenticeshipStatus.Live, true)]
        [TestCase(ApprenticeshipStatus.WaitingToStart, true)]
        [TestCase(ApprenticeshipStatus.Completed, false)]
        public async Task ShowChangeProviderLink_IsMapped_For_ApprenticeshipStatus(ApprenticeshipStatus apprenticeshipStatus, bool expected)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = apprenticeshipStatus;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.ContinuedById = null;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.DeliveryModel = DeliveryModel.Regular;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.ShowChangeTrainingProviderLink.Should().Be(expected);
        }

        [TestCase(ApprenticeshipStatus.Stopped)]
        [TestCase(ApprenticeshipStatus.Paused)]
        [TestCase(ApprenticeshipStatus.Live)]
        [TestCase(ApprenticeshipStatus.WaitingToStart)]
        [TestCase(ApprenticeshipStatus.Completed)]
        public async Task ShowChangeTrainingProviderLink_IsFalse_For_ApprenticeshipUnit(ApprenticeshipStatus apprenticeshipStatus)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = apprenticeshipStatus;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.ContinuedById = null;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.DeliveryModel = DeliveryModel.Regular;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType = LearningType.ApprenticeshipUnit;

            var result = await _mapper.Map(_request);

            result.ShowChangeTrainingProviderLink.Should().BeFalse();
        }

        [TestCase(DeliveryModel.PortableFlexiJob, false)]
        [TestCase(DeliveryModel.Regular, true)]
        public async Task ShowChangeTrainingProviderLink_IsMapped_When_DeliveryModelIsSet(DeliveryModel dm, bool expected)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Stopped;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.ContinuedById = null;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.DeliveryModel = dm;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expected, Is.EqualTo(result.ShowChangeTrainingProviderLink));
        }

        [TestCase(ApprenticeshipIdFirst, 0, 3)]
        [TestCase(ApprenticeshipIdMiddle, 1, 3)]
        [TestCase(ApprenticeshipIdLast, 2, 3)]
        public async Task TrainingProviderHistory_IsMapped_When_Change_Of_Provider_Chain(long apprenticeshipId, int linkHidden, int historyCount)
        {
            //Arrange
            DateTime now = DateTime.Now;
            _request.ApprenticeshipHashedId = $"A{apprenticeshipId}";
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Id = apprenticeshipId;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.WaitingToStart;
            GetManageApprenticeshipDetailsResponse.ChangeOfProviderChain = new List<GetChangeOfProviderLinkResponse.ChangeOfProviderLink>
            {
                new()
                {
                    ApprenticeshipId = ApprenticeshipIdFirst,
                    StartDate = now,
                    EndDate = now.AddDays(10),
                    StopDate = null,
                    ProviderName = "ProviderFirst",
                    CreatedOn = now.AddDays(-12)
                },
                new()
                {
                    ApprenticeshipId = ApprenticeshipIdMiddle,
                    StartDate = now.AddDays(-10),
                    EndDate = now.AddDays(-5),
                    StopDate = now.AddDays(-10),
                    ProviderName = "ProviderMiddle",
                    CreatedOn = now.AddDays(-22)
                },
                new()
                {
                    ApprenticeshipId = ApprenticeshipIdLast,
                    StartDate = now.AddDays(-20),
                    EndDate = now.AddDays(-15),
                    StopDate = now.AddDays(-20),
                    ProviderName = "ProviderLast",
                    CreatedOn = now.AddDays(-30)
                }
            };

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(result.TrainingProviderHistory.Count, Is.EqualTo(historyCount));

            for (int counter = 0; counter < result.TrainingProviderHistory.Count; counter++)
            {
                if (counter == linkHidden)
                    Assert.IsFalse(result.TrainingProviderHistory[counter].ShowLink);
                else
                    Assert.IsTrue(result.TrainingProviderHistory[counter].ShowLink);
            }
        }

        [TestCase(null)]
        [TestCase(ConfirmationStatus.Unconfirmed)]
        [TestCase(ConfirmationStatus.Confirmed)]
        [TestCase(ConfirmationStatus.Overdue)]
        public async Task GetApprenticeshipConfirmationStatus_IsMappedCorrectly(ConfirmationStatus? confirmationStatus)
        {
            // Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship = autoFixture.Build<GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse>()
                .With(x => x.Id, ApprenticeshipIdFirst)
                .With(x => x.CourseCode, "ABC")
                .With(x => x.Version, "1.0")
                .With(x => x.DateOfBirth, autoFixture.Create<DateTime>())
                .With(x => x.ConfirmationStatus, confirmationStatus).Create();

            _apprenticeshipDetailsResponse = autoFixture.Create<GetManageApprenticeshipDetailsResponse.GetApprenticeshipResponse>();

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());

            // Act
            var result = await _mapper.Map(_request);

            // Assert
            Assert.That(result.ConfirmationStatus, Is.EqualTo(confirmationStatus));
        }

        [Test]
        public async Task CheckEmailIsMappedCorrectly()
        {
            var result = await _mapper.Map(_request);

            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.Email, Is.EqualTo(result.Email));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task CheckEmailShouldBePresentIsMappedCorrectly(bool expected)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.EmailShouldBePresent = expected;

            var result = await _mapper.Map(_request);

            Assert.That(expected, Is.EqualTo(result.EmailShouldBePresent));
        }

        [Test]
        public async Task VersionOptionsAreMappedCorrectly()
        {
            var result = await _mapper.Map(_request);

            Assert.That(_getTrainingProgrammeByStandardUId.TrainingProgramme.Options, Is.EqualTo(result.VersionOptions));
        }

        [Test]
        public async Task RecognisePriorLearning_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.RecognisePriorLearning, Is.EqualTo(result.RecognisePriorLearning));
        }

        [Test]
        public async Task PriceReducedByIsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.PriceReducedBy, Is.EqualTo(result.PriceReducedBy));
        }

        [Test]
        public async Task DurationReducedByIsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(GetManageApprenticeshipDetailsResponse.Apprenticeship.DurationReducedBy, Is.EqualTo(result.DurationReducedBy));
        }

        [Test]
        public async Task HasPendingOverlappingTrainingDateRequestIsMappedWhenStatusIsPending()
        {
            //Arrange
            _overlappingTrainingDateRequestResponce = autoFixture.Create<GetApprenticeshipOverlappingTrainingDateResponse>();
            _overlappingTrainingDateRequestResponce.ApprenticeshipOverlappingTrainingDates.First().Status = OverlappingTrainingDateRequestStatus.Pending;

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(result.HasPendingOverlappingTrainingDateRequest, Is.True);
        }

        [Test]
        public async Task HasPendingOverlappingTrainingDateRequestIsMappedWhenNooverlappingTrainingDateRequest()
        {
            //Arrange
            _overlappingTrainingDateRequestResponce = null;

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(result.HasPendingOverlappingTrainingDateRequest, Is.True);
        }

        [Test]
        public async Task HasPendingOverlappingTrainingDateRequestIsMappedWhenStatusIsRejected()
        {
            //Arrange
            _overlappingTrainingDateRequestResponce = autoFixture.Create<GetApprenticeshipOverlappingTrainingDateResponse>();
            foreach (var request in _overlappingTrainingDateRequestResponce.ApprenticeshipOverlappingTrainingDates)
            {
                request.Status = OverlappingTrainingDateRequestStatus.Rejected;
            }

            _mapper = new ApprenticeshipDetailsRequestToViewModelMapper(_mockCommitmentsApiClient.Object, _mockEncodingService.Object, _approvalsApiClient.Object, Mock.Of<ILogger<ApprenticeshipDetailsRequestToViewModelMapper>>(), GetMockUrlBuilder());

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(result.HasPendingOverlappingTrainingDateRequest, Is.True);
        }

        [TestCase(OverlappingTrainingDateRequestStatus.Pending, false)]
        [TestCase(OverlappingTrainingDateRequestStatus.Resolved, true)]
        [TestCase(OverlappingTrainingDateRequestStatus.Rejected, true)]
        public async Task CheckEnableEdit_WhenMappingOverlappingTrainingDateRequest_IsMapped(OverlappingTrainingDateRequestStatus status, bool expected)
        {
            //Arrange
            GetManageApprenticeshipDetailsResponse.ApprenticeshipUpdates = new List<ApprenticeshipUpdate>
            {
                new()
                {
                    OriginatingParty = Party.None
                }
            };

            GetManageApprenticeshipDetailsResponse.DataLocks = new List<GetDataLockResponse.DataLock>();

            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = ApprenticeshipStatus.Live;

            GetManageApprenticeshipDetailsResponse.OverlappingTrainingDateRequest = autoFixture.Create<List<GetApprenticeshipOverlappingTrainingDateResponse.ApprenticeshipOverlappingTrainingDate>>();

            foreach (var request in GetManageApprenticeshipDetailsResponse.OverlappingTrainingDateRequest)
            {
                request.Status = status;
            }

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            Assert.That(expected, Is.EqualTo(result.EnableEdit));
        }

        [Test]
        public async Task LearnerType_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            GetManageApprenticeshipDetailsResponse.Apprenticeship.LearningType.Should().Be(result.LearningType);
        }

        [Test]
        public async Task WithdrawnReasonCode_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.WithdrawnReasonCode.Should().Be(GetManageApprenticeshipDetailsResponse.Apprenticeship.WithdrawnReasonCode);
        }

        [TestCase(ApprenticeshipStatus.Stopped, null, true)]
        [TestCase(ApprenticeshipStatus.Stopped, 1, false)]
        [TestCase(ApprenticeshipStatus.Live, null, false)]
        public async Task CanEditStopDate_IsSetIfWithdrawnReason(ApprenticeshipStatus status, int? withdrawnReasonCode, bool expected)
        {
            // Arrange
            GetManageApprenticeshipDetailsResponse.Apprenticeship.WithdrawnReasonCode = withdrawnReasonCode;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.Status = status;

            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.CanEditStopDate.Should().Be(expected);
        }

        [Test]
        public async Task PendingApprovalRequestId_IsMapped()
        {
            //Act
            var result = await _mapper.Map(_request);

            //Assert
            result.PendingApprovalRequestId.Should().Be(GetManageApprenticeshipDetailsResponse.Apprenticeship.PendingApprovalRequestId);
        }

        private void WithEmployerVerificationStatus(int? status, string notes)
        {
            GetManageApprenticeshipDetailsResponse.Apprenticeship.EmployerVerificationStatus = status;
            GetManageApprenticeshipDetailsResponse.Apprenticeship.EmployerVerificationNotes = notes;
        }

        private static UrlBuilder GetMockUrlBuilder()
        {
            return new UrlBuilder(MockUrlBuilderEnvironment);
        }
    }
}