using System.Globalization;

using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Docker;
using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Aspire.Hosting.Dotnet;

using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDockerComposeEnvironment("compose")
    .WithDashboard(false);

IResourceBuilder<ParameterResource> serviceVersion = builder.AddParameter("service-version");
string repositoryRoot = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "..", ".."));
string gatewayName = Required(builder.Configuration, "Gateway:Name");
string gatewayImage = Required(builder.Configuration, "Gateway:Image");
string gatewayDockerfile = Required(builder.Configuration, "Gateway:Dockerfile");
string gatewayProject = Required(builder.Configuration, "Gateway:Project");
string gatewayAssembly = Required(builder.Configuration, "Gateway:Assembly");
string learningName = Required(builder.Configuration, "Learning:Name");
string learningMigrateName = Required(builder.Configuration, "Learning:MigrateName");
string learningImage = Required(builder.Configuration, "Learning:Image");
string learningDockerfile = Required(builder.Configuration, "Learning:Dockerfile");
string learningProject = Required(builder.Configuration, "Learning:Project");
string learningAssembly = Required(builder.Configuration, "Learning:Assembly");
string learningBaseImage = Required(builder.Configuration, "Learning:BaseImage");
string learningRelayName = Required(builder.Configuration, "Learning:RelayName");
string learningRelayImage = Required(builder.Configuration, "Learning:RelayImage");
string learningRelayProject = Required(builder.Configuration, "Learning:RelayProject");
string learningRelayAssembly = Required(builder.Configuration, "Learning:RelayAssembly");
string learningRelayBaseImage = Required(builder.Configuration, "Learning:RelayBaseImage");
string learningProjectorName = Required(builder.Configuration, "Learning:ProjectorName");
string learningProjectorImage = Required(builder.Configuration, "Learning:ProjectorImage");
string learningProjectorProject = Required(builder.Configuration, "Learning:ProjectorProject");
string learningProjectorAssembly = Required(builder.Configuration, "Learning:ProjectorAssembly");
string learningProjectorBaseImage = Required(builder.Configuration, "Learning:ProjectorBaseImage");
string identityName = Required(builder.Configuration, "Identity:Name");
string identityMigrateName = Required(builder.Configuration, "Identity:MigrateName");
string identityRelayName = Required(builder.Configuration, "Identity:RelayName");
string identityImage = Required(builder.Configuration, "Identity:Image");
string identityRelayImage = Required(builder.Configuration, "Identity:RelayImage");
string identityDockerfile = Required(builder.Configuration, "Identity:Dockerfile");
string identityProject = Required(builder.Configuration, "Identity:Project");
string identityAssembly = Required(builder.Configuration, "Identity:Assembly");
string identityRelayProject = Required(builder.Configuration, "Identity:RelayProject");
string identityRelayAssembly = Required(builder.Configuration, "Identity:RelayAssembly");
string identityBaseImage = Required(builder.Configuration, "Identity:BaseImage");
string identityRelayBaseImage = Required(builder.Configuration, "Identity:RelayBaseImage");
string newsName = Required(builder.Configuration, "News:Name");
string newsRelayName = Required(builder.Configuration, "News:RelayName");
string newsProjectorName = Required(builder.Configuration, "News:ProjectorName");
string newsImage = Required(builder.Configuration, "News:Image");
string newsRelayImage = Required(builder.Configuration, "News:RelayImage");
string newsProjectorImage = Required(builder.Configuration, "News:ProjectorImage");
string newsDockerfile = Required(builder.Configuration, "News:Dockerfile");
string newsProject = Required(builder.Configuration, "News:Project");
string newsAssembly = Required(builder.Configuration, "News:Assembly");
string newsRelayProject = Required(builder.Configuration, "News:RelayProject");
string newsRelayAssembly = Required(builder.Configuration, "News:RelayAssembly");
string newsProjectorProject = Required(builder.Configuration, "News:ProjectorProject");
string newsProjectorAssembly = Required(builder.Configuration, "News:ProjectorAssembly");
string newsBaseImage = Required(builder.Configuration, "News:BaseImage");
string newsRelayBaseImage = Required(builder.Configuration, "News:RelayBaseImage");
string newsProjectorBaseImage = Required(builder.Configuration, "News:ProjectorBaseImage");
string cvName = Required(builder.Configuration, "Cv:Name");
string cvRelayName = Required(builder.Configuration, "Cv:RelayName");
string cvProjectorName = Required(builder.Configuration, "Cv:ProjectorName");
string cvImage = Required(builder.Configuration, "Cv:Image");
string cvRelayImage = Required(builder.Configuration, "Cv:RelayImage");
string cvProjectorImage = Required(builder.Configuration, "Cv:ProjectorImage");
string cvDockerfile = Required(builder.Configuration, "Cv:Dockerfile");
string cvProject = Required(builder.Configuration, "Cv:Project");
string cvAssembly = Required(builder.Configuration, "Cv:Assembly");
string cvRelayProject = Required(builder.Configuration, "Cv:RelayProject");
string cvRelayAssembly = Required(builder.Configuration, "Cv:RelayAssembly");
string cvProjectorProject = Required(builder.Configuration, "Cv:ProjectorProject");
string cvProjectorAssembly = Required(builder.Configuration, "Cv:ProjectorAssembly");
string cvBaseImage = Required(builder.Configuration, "Cv:BaseImage");
string cvRelayBaseImage = Required(builder.Configuration, "Cv:RelayBaseImage");
string cvProjectorBaseImage = Required(builder.Configuration, "Cv:ProjectorBaseImage");
string contactName = Required(builder.Configuration, "Contact:Name");
string contactRelayName = Required(builder.Configuration, "Contact:RelayName");
string contactProjectorName = Required(builder.Configuration, "Contact:ProjectorName");
string contactPushName = Required(builder.Configuration, "Contact:PushName");
string contactImage = Required(builder.Configuration, "Contact:Image");
string contactRelayImage = Required(builder.Configuration, "Contact:RelayImage");
string contactProjectorImage = Required(builder.Configuration, "Contact:ProjectorImage");
string contactPushImage = Required(builder.Configuration, "Contact:PushImage");
string contactDockerfile = Required(builder.Configuration, "Contact:Dockerfile");
string contactProject = Required(builder.Configuration, "Contact:Project");
string contactAssembly = Required(builder.Configuration, "Contact:Assembly");
string contactRelayProject = Required(builder.Configuration, "Contact:RelayProject");
string contactRelayAssembly = Required(builder.Configuration, "Contact:RelayAssembly");
string contactProjectorProject = Required(builder.Configuration, "Contact:ProjectorProject");
string contactProjectorAssembly = Required(builder.Configuration, "Contact:ProjectorAssembly");
string contactPushProject = Required(builder.Configuration, "Contact:PushProject");
string contactPushAssembly = Required(builder.Configuration, "Contact:PushAssembly");
string contactBaseImage = Required(builder.Configuration, "Contact:BaseImage");
string contactRelayBaseImage = Required(builder.Configuration, "Contact:RelayBaseImage");
string contactProjectorBaseImage = Required(builder.Configuration, "Contact:ProjectorBaseImage");
string contactPushBaseImage = Required(builder.Configuration, "Contact:PushBaseImage");
int gatewayPort = RequiredPort(builder.Configuration, "Gateway:Port");
string gatewayHost = Required(builder.Configuration, "Gateway:Host");
string webName = Required(builder.Configuration, "Web:Name");
string webImage = Required(builder.Configuration, "Web:Image");
string webDockerfile = Required(builder.Configuration, "Web:Dockerfile");
string webVersion = Required(builder.Configuration, "Web:Version");
string telemetryName = Required(builder.Configuration, "Telemetry:Name");
string telemetryScheme = Required(builder.Configuration, "Telemetry:Scheme");
string telemetryImage = Required(builder.Configuration, "Telemetry:Image");
string telemetryTag = Required(builder.Configuration, "Telemetry:Tag");
int grpcPort = RequiredPort(builder.Configuration, "Telemetry:GrpcPort");
int httpPort = RequiredPort(builder.Configuration, "Telemetry:HttpPort");
int grafanaPort = RequiredPort(builder.Configuration, "Telemetry:GrafanaPort");
string telemetryHost = Required(builder.Configuration, "Telemetry:Host");
string kafkaName = Required(builder.Configuration, "Kafka:Name");
string kafkaInitName = Required(builder.Configuration, "Kafka:InitName");
string kafkaImage = Required(builder.Configuration, "Kafka:Image");
string kafkaTag = Required(builder.Configuration, "Kafka:Tag");
int kafkaPort = RequiredPort(builder.Configuration, "Kafka:Port");
int kafkaHostPort = RequiredPort(builder.Configuration, "Kafka:HostPort");
string kafkaClusterId = Required(builder.Configuration, "Kafka:ClusterId");
string kafkaScript = Path.Combine(repositoryRoot, "deploy", "kafka", "create-topics.sh");
string kafkaPortText = kafkaPort.ToString(CultureInfo.InvariantCulture);
string kafkaHostPortText = kafkaHostPort.ToString(CultureInfo.InvariantCulture);
string kafkaBootstrap = kafkaName + ":" + kafkaPortText;
List<IConfigurationSection> telemetryMounts = [];
foreach (IConfigurationSection mount in builder.Configuration.GetSection("Telemetry:Mounts").GetChildren())
{
    Required(mount, "Source");
    Required(mount, "Target");
    telemetryMounts.Add(mount);
}

if (telemetryMounts.Count == 0)
{
    throw new InvalidOperationException("Brak Telemetry:Mounts.");
}

builder.AddContainer(telemetryName, telemetryImage, telemetryTag)
    .WithEndpoint(targetPort: grpcPort, name: "otlp-grpc", isExternal: false, isProxied: false)
    .WithEndpoint(targetPort: httpPort, name: "otlp-http", isExternal: false, isProxied: false)
    .WithHttpEndpoint(targetPort: grafanaPort, port: grafanaPort, name: "grafana", isProxied: false)
    .PublishAsDockerComposeService((_, service) => BindTelemetryOnLoopback(service));

IResourceBuilder<PostgresServerResource> postgres = builder.AddPostgres("postgres")
    .WithImage("postgres", "18")
    .WithDataVolume("jjdevhub-postgres")
    .WithInitFiles(Path.Combine(repositoryRoot, "deploy", "postgres"));
IResourceBuilder<ParameterResource> learningWritePassword = DatabasePassword(builder, "learning_write");
IResourceBuilder<ParameterResource> learningReadPassword = DatabasePassword(builder, "learning_read");
IResourceBuilder<ParameterResource> identityWritePassword = DatabasePassword(builder, "identity_write");
IResourceBuilder<ParameterResource> newsWritePassword = DatabasePassword(builder, "news_write");
IResourceBuilder<ParameterResource> newsReadPassword = DatabasePassword(builder, "news_read");
IResourceBuilder<ParameterResource> cvWritePassword = DatabasePassword(builder, "cv_write");
IResourceBuilder<ParameterResource> cvReadPassword = DatabasePassword(builder, "cv_read");
IResourceBuilder<ParameterResource> contactWritePassword = DatabasePassword(builder, "contact_write");
IResourceBuilder<ParameterResource> contactReadPassword = DatabasePassword(builder, "contact_read");
foreach (string databaseName in DatabaseNames())
{
    postgres = postgres.WithEnvironment(
        PasswordEnvironment(databaseName),
        PasswordFor(
            builder,
            databaseName,
            learningWritePassword,
            learningReadPassword,
            identityWritePassword,
            newsWritePassword,
            newsReadPassword,
            cvWritePassword,
            cvReadPassword,
            contactWritePassword,
            contactReadPassword));
}

postgres.PublishAsDockerComposeService((_, service) => BindPostgres(service));

IResourceBuilder<ContainerResource> kafka = builder.AddContainer(kafkaName, kafkaImage, kafkaTag)
    .WithContainerName(kafkaName)
    .WithEnvironment("KAFKA_NODE_ID", "1")
    .WithEnvironment("KAFKA_PROCESS_ROLES", "broker,controller")
    .WithEnvironment("KAFKA_LISTENERS", "PLAINTEXT://:" + kafkaPortText + ",HOST://:" + kafkaHostPortText + ",CONTROLLER://:9093")
    .WithEnvironment("KAFKA_ADVERTISED_LISTENERS", "PLAINTEXT://" + kafkaBootstrap + ",HOST://localhost:" + kafkaHostPortText)
    .WithEnvironment("KAFKA_LISTENER_SECURITY_PROTOCOL_MAP", "CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT,HOST:PLAINTEXT")
    .WithEnvironment("KAFKA_INTER_BROKER_LISTENER_NAME", "PLAINTEXT")
    .WithEnvironment("KAFKA_CONTROLLER_LISTENER_NAMES", "CONTROLLER")
    .WithEnvironment("KAFKA_CONTROLLER_QUORUM_VOTERS", "1@" + kafkaName + ":9093")
    .WithEnvironment("KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR", "1")
    .WithEnvironment("KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR", "1")
    .WithEnvironment("KAFKA_TRANSACTION_STATE_LOG_MIN_ISR", "1")
    .WithEnvironment("KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS", "0")
    .WithEnvironment("KAFKA_NUM_PARTITIONS", "1")
    .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "false")
    .WithEnvironment("KAFKA_SHARE_COORDINATOR_STATE_TOPIC_REPLICATION_FACTOR", "1")
    .WithEnvironment("KAFKA_SHARE_COORDINATOR_STATE_TOPIC_MIN_ISR", "1")
    .WithEnvironment("CLUSTER_ID", kafkaClusterId)
    .WithEndpoint(port: kafkaPort, targetPort: kafkaPort, name: "broker", isProxied: false)
    .WithEndpoint(port: kafkaHostPort, targetPort: kafkaHostPort, name: "host", isProxied: false);
kafka.PublishAsDockerComposeService((_, service) => BindKafka(service));

IResourceBuilder<ContainerResource> kafkaInit = builder.AddContainer(kafkaInitName, kafkaImage, kafkaTag)
    .WithEntrypoint("/bin/bash")
    .WithArgs("/opt/kafka/create-topics.sh")
    .WithBindMount(kafkaScript, "/opt/kafka/create-topics.sh", isReadOnly: true)
    .WithEnvironment("BOOTSTRAP_SERVER", kafkaBootstrap)
    .WaitFor(kafka)
    .PublishAsDockerComposeService((_, service) => BindKafkaInit(service));

IResourceBuilder<IResourceWithConnectionString> learningWrite = builder.AddConnectionString(
    "learning-write",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=learning_write_owner;Password={learningWritePassword};Database=learning_write"));
IResourceBuilder<IResourceWithConnectionString> learningRead = builder.AddConnectionString(
    "learning-read",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=learning_read_owner;Password={learningReadPassword};Database=learning_read"));
IResourceBuilder<IResourceWithConnectionString> identityWrite = builder.AddConnectionString(
    "identity-write",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=identity_write_owner;Password={identityWritePassword};Database=identity_write"));
IResourceBuilder<IResourceWithConnectionString> newsWrite = builder.AddConnectionString(
    "news-write",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=news_write_owner;Password={newsWritePassword};Database=news_write"));
IResourceBuilder<IResourceWithConnectionString> newsRead = builder.AddConnectionString(
    "news-read",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=news_read_owner;Password={newsReadPassword};Database=news_read"));
IResourceBuilder<IResourceWithConnectionString> cvWrite = builder.AddConnectionString(
    "cv-write",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=cv_write_owner;Password={cvWritePassword};Database=cv_write"));
IResourceBuilder<IResourceWithConnectionString> cvRead = builder.AddConnectionString(
    "cv-read",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=cv_read_owner;Password={cvReadPassword};Database=cv_read"));
IResourceBuilder<IResourceWithConnectionString> contactWrite = builder.AddConnectionString(
    "contact-write",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=contact_write_owner;Password={contactWritePassword};Database=contact_write"));
IResourceBuilder<IResourceWithConnectionString> contactRead = builder.AddConnectionString(
    "contact-read",
    ReferenceExpression.Create(
        $"Host={postgres.Resource.Host};Port={postgres.Resource.Port};Username=contact_read_owner;Password={contactReadPassword};Database=contact_read"));

IResourceBuilder<DotnetProjectResource> learningApi = builder.AddDotnetProject(learningName, "../../services/Learning/Learning.Api/Learning.Api.csproj")
    .WithReference(learningWrite)
    .WithReference(learningRead)
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", learningName)
    .WaitFor(postgres)
    .PublishAsDockerFile(container => ConfigureLearningImage(container, false));

builder.AddDotnetProject(learningMigrateName, "../../services/Learning/Learning.Api/Learning.Api.csproj")
    .WithArgs("migrate")
    .WithExplicitStart()
    .WithReference(learningWrite)
    .WaitFor(postgres)
    .PublishAsDockerFile(container => ConfigureLearningImage(container, true));

builder.AddDotnetProject(learningRelayName, "../../services/Learning/Learning.Relay/Learning.Relay.csproj")
    .WithReference(learningWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Relay__PollIntervalMs", "500")
    .WithEnvironment("HEALTH_PORT", "8082")
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", learningRelayName)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigureRelayImage(container));

builder.AddDotnetProject(learningProjectorName, "../../services/Learning/Learning.Projector/Learning.Projector.csproj")
    .WithReference(learningRead)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Projector__MaxAttempts", "5")
    .WithEnvironment("HEALTH_PORT", "8083")
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", learningProjectorName)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigureProjectorImage(container));

IResourceBuilder<DotnetProjectResource> identityMigrate = builder.AddDotnetProject(identityMigrateName, "../../services/Identity/Identity.Api/Identity.Api.csproj")
    .WithArgs("migrate")
    .WithExplicitStart()
    .WithReference(identityWrite)
    .WaitFor(postgres)
    .PublishAsDockerFile(container => ConfigureIdentityImage(container, true));

IResourceBuilder<DotnetProjectResource> identityApi = builder.AddDotnetProject(identityName, "../../services/Identity/Identity.Api/Identity.Api.csproj")
    .WithReference(identityWrite)
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", identityName)
    .WaitFor(postgres)
    .WaitForCompletion(identityMigrate)
    .PublishAsDockerFile(container => ConfigureIdentityImage(container, false));

builder.AddDotnetProject(identityRelayName, "../../services/Identity/Identity.Relay/Identity.Relay.csproj")
    .WithReference(identityWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Relay__PollIntervalMs", "500")
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .WaitForCompletion(identityMigrate)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        identityDockerfile,
        identityRelayProject,
        identityRelayAssembly,
        identityRelayBaseImage,
        (resource, service) => BindIdentityRelayOnCompose(resource, service)));

IResourceBuilder<DotnetProjectResource> newsApi = builder.AddDotnetProject(newsName, "../../services/News/News.Api/News.Api.csproj")
    .WithReference(newsWrite)
    .WithReference(newsRead)
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", newsName)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        newsDockerfile,
        newsProject,
        newsAssembly,
        newsBaseImage,
        (resource, service) => BindPublishedApiOnCompose(
            resource,
            service,
            newsImage,
            newsDockerfile,
            newsProject,
            newsAssembly,
            newsBaseImage,
            true)));

builder.AddDotnetProject(newsRelayName, "../../services/News/News.Relay/News.Relay.csproj")
    .WithReference(newsWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Relay__PollIntervalMs", "500")
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        newsDockerfile,
        newsRelayProject,
        newsRelayAssembly,
        newsRelayBaseImage,
        (resource, service) => BindPublishedRelayOnCompose(
            resource,
            service,
            newsRelayImage,
            newsDockerfile,
            newsRelayProject,
            newsRelayAssembly,
            newsRelayBaseImage,
            "500")));

builder.AddDotnetProject(newsProjectorName, "../../services/News/News.Projector/News.Projector.csproj")
    .WithReference(newsRead)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        newsDockerfile,
        newsProjectorProject,
        newsProjectorAssembly,
        newsProjectorBaseImage,
        (resource, service) => BindPublishedWorkerOnCompose(
            resource,
            service,
            newsProjectorImage,
            newsDockerfile,
            newsProjectorProject,
            newsProjectorAssembly,
            newsProjectorBaseImage)));

IResourceBuilder<DotnetProjectResource> cvApi = builder.AddDotnetProject(cvName, "../../services/Cv/Cv.Api/Cv.Api.csproj")
    .WithReference(cvWrite)
    .WithReference(cvRead)
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", cvName)
    .WaitFor(postgres)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        cvDockerfile,
        cvProject,
        cvAssembly,
        cvBaseImage,
        (resource, service) => BindPublishedApiOnCompose(
            resource,
            service,
            cvImage,
            cvDockerfile,
            cvProject,
            cvAssembly,
            cvBaseImage,
            false)));

builder.AddDotnetProject(cvRelayName, "../../services/Cv/Cv.Relay/Cv.Relay.csproj")
    .WithReference(cvWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        cvDockerfile,
        cvRelayProject,
        cvRelayAssembly,
        cvRelayBaseImage,
        (resource, service) => BindPublishedRelayOnCompose(
            resource,
            service,
            cvRelayImage,
            cvDockerfile,
            cvRelayProject,
            cvRelayAssembly,
            cvRelayBaseImage,
            null)));

builder.AddDotnetProject(cvProjectorName, "../../services/Cv/Cv.Projector/Cv.Projector.csproj")
    .WithReference(cvRead)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        cvDockerfile,
        cvProjectorProject,
        cvProjectorAssembly,
        cvProjectorBaseImage,
        (resource, service) => BindPublishedWorkerOnCompose(
            resource,
            service,
            cvProjectorImage,
            cvDockerfile,
            cvProjectorProject,
            cvProjectorAssembly,
            cvProjectorBaseImage)));

IResourceBuilder<DotnetProjectResource> contactApi = builder.AddDotnetProject(contactName, "../../services/Contact/Contact.Api/Contact.Api.csproj")
    .WithReference(contactWrite)
    .WithReference(contactRead)
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", contactName)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        contactDockerfile,
        contactProject,
        contactAssembly,
        contactBaseImage,
        (resource, service) => BindPublishedApiOnCompose(
            resource,
            service,
            contactImage,
            contactDockerfile,
            contactProject,
            contactAssembly,
            contactBaseImage,
            true)));

builder.AddDotnetProject(contactRelayName, "../../services/Contact/Contact.Relay/Contact.Relay.csproj")
    .WithReference(contactWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Relay__PollIntervalMs", "500")
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        contactDockerfile,
        contactRelayProject,
        contactRelayAssembly,
        contactRelayBaseImage,
        (resource, service) => BindPublishedRelayOnCompose(
            resource,
            service,
            contactRelayImage,
            contactDockerfile,
            contactRelayProject,
            contactRelayAssembly,
            contactRelayBaseImage,
            "500")));

builder.AddDotnetProject(contactProjectorName, "../../services/Contact/Contact.Projector/Contact.Projector.csproj")
    .WithReference(contactRead)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        contactDockerfile,
        contactProjectorProject,
        contactProjectorAssembly,
        contactProjectorBaseImage,
        (resource, service) => BindPublishedWorkerOnCompose(
            resource,
            service,
            contactProjectorImage,
            contactDockerfile,
            contactProjectorProject,
            contactProjectorAssembly,
            contactProjectorBaseImage)));

builder.AddDotnetProject(contactPushName, "../../services/Contact/Contact.Push/Contact.Push.csproj")
    .WithReference(contactWrite)
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WithEnvironment("Push__Enabled", "false")
    .WaitFor(postgres)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit)
    .PublishAsDockerFile(container => ConfigurePublishedImage(
        container,
        contactDockerfile,
        contactPushProject,
        contactPushAssembly,
        contactPushBaseImage,
        (resource, service) => BindContactPushOnCompose(resource, service)));

learningApi
    .WithEnvironment("Kafka__BootstrapServers", "localhost:" + kafkaHostPortText)
    .WaitFor(kafka)
    .WaitForCompletion(kafkaInit);

IResourceBuilder<ContainerResource> web = builder.AddDockerfile(webName, repositoryRoot, webDockerfile)
    .WithBuildArg("WEB_VERSION", webVersion)
    .WithHttpEndpoint(targetPort: 8080, name: "http", isProxied: false)
    .PublishAsDockerComposeService((resource, service) => BindWebOnCompose(resource, service));

IResourceBuilder<DotnetProjectResource> gatewayApi = builder.AddDotnetProject(gatewayName, "../../gateway/JJDevHub.Gateway/JJDevHub.Gateway.csproj")
    .WithEnvironment("SERVICE_VERSION", serviceVersion)
    .WithEnvironment("OTEL_SERVICE_NAME", gatewayName)
    .WithReference(identityApi)
    .WithReference(newsApi)
    .WithReference(learningApi)
    .WithReference(cvApi)
    .WithReference(contactApi)
    .WaitFor(web)
    .PublishAsDockerFile(container => ConfigureGatewayImage(container));

learningApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));
newsApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));
cvApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));
contactApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));
identityApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));
identityApi.WithEnvironment("Auth__Issuer", identityApi.GetEndpoint("http"));
gatewayApi.WithEnvironment("Auth__Authority", identityApi.GetEndpoint("http"));

await builder.Build().RunAsync();

string Required(IConfiguration configuration, string key)
{
    string? value = configuration[key];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Brak {key}.");
    }

    return value;
}

int RequiredPort(IConfiguration configuration, string key)
{
    string text = Required(configuration, key);
    if (!int.TryParse(text, out int port))
    {
        throw new InvalidOperationException($"Zły port {key}.");
    }

    return port;
}

string OtelEndpoint()
{
    return telemetryScheme
        + "://"
        + telemetryName
        + ":"
        + grpcPort.ToString(CultureInfo.InvariantCulture);
}

void ConfigureLearningImage(IResourceBuilder<ContainerResource> container, bool migrate)
{
    container.WithDockerfile(repositoryRoot, learningDockerfile);
    container.WithBuildArg("PROJECT", learningProject);
    container.WithBuildArg("ASSEMBLY", learningAssembly);
    container.WithBuildArg("BASE_IMAGE", learningBaseImage);
    container.PublishAsDockerComposeService((resource, service) =>
        BindLearningOnCompose(resource, service, migrate));
}

void BindLearningOnCompose(DockerComposeServiceResource resource, Service service, bool migrate)
{
    service.Image = learningImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = learningDockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = learningProject,
            ["ASSEMBLY"] = learningAssembly,
            ["BASE_IMAGE"] = learningBaseImage,
        },
    };
    service.Entrypoint = ["dotnet", "/app/entrypoint.dll"];
    service.Ports = [];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.Environment["Auth__Authority"] = "http://" + identityName + ":8080";
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn["postgres"] = new ServiceDependency { Condition = "service_started" };
    if (!migrate)
    {
        return;
    }

    service.Command = ["migrate"];
    service.Restart = "no";
}

void ConfigureRelayImage(IResourceBuilder<ContainerResource> container)
{
    container.WithDockerfile(repositoryRoot, learningDockerfile);
    container.WithBuildArg("PROJECT", learningRelayProject);
    container.WithBuildArg("ASSEMBLY", learningRelayAssembly);
    container.WithBuildArg("BASE_IMAGE", learningRelayBaseImage);
    container.PublishAsDockerComposeService((resource, service) =>
        BindRelayOnCompose(resource, service));
}

void BindRelayOnCompose(DockerComposeServiceResource resource, Service service)
{
    service.Image = learningRelayImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = learningDockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = learningRelayProject,
            ["ASSEMBLY"] = learningRelayAssembly,
            ["BASE_IMAGE"] = learningRelayBaseImage,
        },
    };
    service.Entrypoint = ["dotnet", "/app/entrypoint.dll"];
    service.Ports = [];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.Environment["Kafka__BootstrapServers"] = kafkaBootstrap;
    service.Environment["Relay__PollIntervalMs"] = "500";
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn["postgres"] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn[kafkaName] = new ServiceDependency { Condition = "service_healthy" };
    service.DependsOn[kafkaInitName] = new ServiceDependency { Condition = "service_completed_successfully" };
}

void ConfigureProjectorImage(IResourceBuilder<ContainerResource> container)
{
    container.WithDockerfile(repositoryRoot, learningDockerfile);
    container.WithBuildArg("PROJECT", learningProjectorProject);
    container.WithBuildArg("ASSEMBLY", learningProjectorAssembly);
    container.WithBuildArg("BASE_IMAGE", learningProjectorBaseImage);
    container.PublishAsDockerComposeService((resource, service) =>
        BindProjectorOnCompose(resource, service));
}

void BindProjectorOnCompose(DockerComposeServiceResource resource, Service service)
{
    service.Image = learningProjectorImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = learningDockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = learningProjectorProject,
            ["ASSEMBLY"] = learningProjectorAssembly,
            ["BASE_IMAGE"] = learningProjectorBaseImage,
        },
    };
    service.Entrypoint = ["dotnet", "/app/entrypoint.dll"];
    service.Ports = [];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.Environment["Kafka__BootstrapServers"] = kafkaBootstrap;
    service.Environment["Projector__MaxAttempts"] = "5";
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn["postgres"] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn[kafkaName] = new ServiceDependency { Condition = "service_healthy" };
    service.DependsOn[kafkaInitName] = new ServiceDependency { Condition = "service_completed_successfully" };
}

void ConfigureIdentityImage(IResourceBuilder<ContainerResource> container, bool migrate)
{
    container.WithDockerfile(repositoryRoot, identityDockerfile);
    container.WithBuildArg("PROJECT", identityProject);
    container.WithBuildArg("ASSEMBLY", identityAssembly);
    container.WithBuildArg("BASE_IMAGE", identityBaseImage);
    container.PublishAsDockerComposeService((resource, service) =>
        BindIdentityOnCompose(resource, service, migrate));
}

void BindIdentityOnCompose(DockerComposeServiceResource resource, Service service, bool migrate)
{
    service.Image = identityImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = identityDockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = identityProject,
            ["ASSEMBLY"] = identityAssembly,
            ["BASE_IMAGE"] = identityBaseImage,
        },
    };
    service.Entrypoint = ["dotnet", "/app/entrypoint.dll"];
    service.Ports = [];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.Environment["Auth__Authority"] = "http://" + identityName + ":8080";
    service.Environment["Auth__Issuer"] = "http://" + identityName;
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn["postgres"] = new ServiceDependency { Condition = "service_started" };
    if (migrate)
    {
        service.Command = ["migrate"];
        service.Restart = "no";
        return;
    }

    service.DependsOn[identityMigrateName] = new ServiceDependency { Condition = "service_completed_successfully" };
    MountReadOnly(service, "/etc/jjdevhub/identity-signing.pem", "/etc/jjdevhub/identity-signing.pem");
    MountReadOnly(service, "/etc/jjdevhub/identity-encryption.pem", "/etc/jjdevhub/identity-encryption.pem");
}

void BindIdentityRelayOnCompose(DockerComposeServiceResource resource, Service service)
{
    BindPublishedRelayOnCompose(
        resource,
        service,
        identityRelayImage,
        identityDockerfile,
        identityRelayProject,
        identityRelayAssembly,
        identityRelayBaseImage,
        "500");
    service.DependsOn[identityMigrateName] = new ServiceDependency { Condition = "service_completed_successfully" };
}

void ConfigurePublishedImage(
    IResourceBuilder<ContainerResource> container,
    string dockerfile,
    string project,
    string assembly,
    string baseImage,
    Action<DockerComposeServiceResource, Service> bind)
{
    container.WithDockerfile(repositoryRoot, dockerfile);
    container.WithBuildArg("PROJECT", project);
    container.WithBuildArg("ASSEMBLY", assembly);
    container.WithBuildArg("BASE_IMAGE", baseImage);
    container.PublishAsDockerComposeService(bind);
}

void BindPublishedImage(
    DockerComposeServiceResource resource,
    Service service,
    string image,
    string dockerfile,
    string project,
    string assembly,
    string baseImage)
{
    service.Image = image;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = dockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = project,
            ["ASSEMBLY"] = assembly,
            ["BASE_IMAGE"] = baseImage,
        },
    };
    service.Entrypoint = ["dotnet", "/app/entrypoint.dll"];
    service.Ports = [];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn["postgres"] = new ServiceDependency { Condition = "service_started" };
}

void BindPublishedApiOnCompose(
    DockerComposeServiceResource resource,
    Service service,
    string image,
    string dockerfile,
    string project,
    string assembly,
    string baseImage,
    bool kafka)
{
    BindPublishedImage(resource, service, image, dockerfile, project, assembly, baseImage);
    service.Environment["Auth__Authority"] = "http://" + identityName + ":8080";
    if (kafka)
    {
        BindKafkaDependencies(service);
    }
}

void BindPublishedRelayOnCompose(
    DockerComposeServiceResource resource,
    Service service,
    string image,
    string dockerfile,
    string project,
    string assembly,
    string baseImage,
    string? pollIntervalMs)
{
    BindPublishedWorkerOnCompose(resource, service, image, dockerfile, project, assembly, baseImage);
    if (pollIntervalMs is not null)
    {
        service.Environment["Relay__PollIntervalMs"] = pollIntervalMs;
    }
}

void BindPublishedWorkerOnCompose(
    DockerComposeServiceResource resource,
    Service service,
    string image,
    string dockerfile,
    string project,
    string assembly,
    string baseImage)
{
    BindPublishedImage(resource, service, image, dockerfile, project, assembly, baseImage);
    BindKafkaDependencies(service);
}

void BindContactPushOnCompose(DockerComposeServiceResource resource, Service service)
{
    BindPublishedWorkerOnCompose(
        resource,
        service,
        contactPushImage,
        contactDockerfile,
        contactPushProject,
        contactPushAssembly,
        contactPushBaseImage);
    service.Environment["Push__Enabled"] = "false";
}

void BindKafkaDependencies(Service service)
{
    service.Environment["Kafka__BootstrapServers"] = kafkaBootstrap;
    service.DependsOn[kafkaName] = new ServiceDependency { Condition = "service_healthy" };
    service.DependsOn[kafkaInitName] = new ServiceDependency { Condition = "service_completed_successfully" };
}

void ConfigureGatewayImage(IResourceBuilder<ContainerResource> container)
{
    container.WithDockerfile(repositoryRoot, gatewayDockerfile);
    container.WithBuildArg("PROJECT", gatewayProject);
    container.WithBuildArg("ASSEMBLY", gatewayAssembly);
    container.WithEndpoint("http", BindGatewayHttp);
    container.PublishAsDockerComposeService((resource, service) =>
        BindGatewayOnLoopback(resource, service));
}

void BindGatewayHttp(EndpointAnnotation endpoint)
{
    endpoint.Port = gatewayPort;
    endpoint.TargetPort = gatewayPort;
    endpoint.TargetHost = "+";
}

void BindGatewayOnLoopback(DockerComposeServiceResource resource, Service service)
{
    service.Image = gatewayImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = gatewayDockerfile,
        Args = new Dictionary<string, string>
        {
            ["PROJECT"] = gatewayProject,
            ["ASSEMBLY"] = gatewayAssembly,
        },
    };
    service.Ports = [$"{gatewayHost}:{gatewayPort}:{gatewayPort}"];
    service.Environment["SERVICE_VERSION"] = serviceVersion.AsEnvironmentPlaceholder(resource);
    service.Environment["OTEL_EXPORTER_OTLP_ENDPOINT"] = OtelEndpoint();
    service.Environment["OTEL_EXPORTER_OTLP_PROTOCOL"] = "grpc";
    service.Environment["Auth__Authority"] = "http://" + identityName + ":8080";
    service.DependsOn[telemetryName] = new ServiceDependency { Condition = "service_started" };
    service.DependsOn[webName] = new ServiceDependency { Condition = "service_started" };
}

void BindWebOnCompose(DockerComposeServiceResource _, Service service)
{
    service.Image = webImage;
    service.Build = new Build
    {
        Context = repositoryRoot,
        Dockerfile = webDockerfile,
        Args = new Dictionary<string, string>
        {
            ["WEB_VERSION"] = webVersion,
        },
    };
    service.Ports = [];
}

void BindTelemetryOnLoopback(Service service)
{
    service.Image = $"{telemetryImage}:{telemetryTag}";
    service.ContainerName = telemetryName;
    service.Ports = [$"{telemetryHost}:{grafanaPort}:{grafanaPort}"];
    service.Expose = [grpcPort.ToString(), httpPort.ToString()];
    foreach (IConfigurationSection mount in telemetryMounts)
    {
        MountReadOnly(service, Required(mount, "Source"), Required(mount, "Target"));
    }
}

void BindKafka(Service service)
{
    service.Hostname = kafkaName;
    service.ContainerName = kafkaName;
    service.Ports = [];
    service.Healthcheck = new Healthcheck
    {
        Test =
        [
            "CMD",
            "/opt/kafka/bin/kafka-broker-api-versions.sh",
            "--bootstrap-server",
            "localhost:" + kafkaPortText,
        ],
        Interval = "10s",
        Timeout = "10s",
        Retries = 12,
        StartPeriod = "40s",
    };
}

void BindKafkaInit(Service service)
{
    service.Ports = [];
    service.Restart = "no";
    service.Entrypoint = ["/bin/bash"];
    service.Command = ["/opt/kafka/create-topics.sh"];
    service.DependsOn[kafkaName] = new ServiceDependency { Condition = "service_healthy" };
    if (service.Volumes is null)
    {
        return;
    }

    foreach (Volume volume in service.Volumes)
    {
        if (volume.Target is null)
        {
            continue;
        }

        if (!volume.Target.Equals("/opt/kafka/create-topics.sh", StringComparison.Ordinal))
        {
            continue;
        }

        volume.Type = "bind";
        volume.Source = "../deploy/kafka/create-topics.sh";
        volume.Target = "/opt/kafka/create-topics.sh";
        volume.ReadOnly = true;
    }
}

static void BindPostgres(Service service)
{
    service.Ports = [];
    if (service.Volumes is null)
    {
        return;
    }

    foreach (Volume volume in service.Volumes)
    {
        if (volume.Target is null)
        {
            continue;
        }

        if (!volume.Target.StartsWith("/docker-entrypoint-initdb.d", StringComparison.Ordinal))
        {
            continue;
        }

        volume.Type = "bind";
        volume.Source = "../deploy/postgres";
        volume.Target = "/docker-entrypoint-initdb.d";
        volume.ReadOnly = true;
    }
}

static string[] DatabaseNames()
{
    return
    [
        "identity_write",
        "identity_read",
        "news_write",
        "news_read",
        "learning_write",
        "learning_read",
        "cv_write",
        "cv_read",
        "contact_write",
        "contact_read",
    ];
}

static IResourceBuilder<ParameterResource> PasswordFor(
    IDistributedApplicationBuilder builder,
    string databaseName,
    IResourceBuilder<ParameterResource> learningWritePassword,
    IResourceBuilder<ParameterResource> learningReadPassword,
    IResourceBuilder<ParameterResource> identityWritePassword,
    IResourceBuilder<ParameterResource> newsWritePassword,
    IResourceBuilder<ParameterResource> newsReadPassword,
    IResourceBuilder<ParameterResource> cvWritePassword,
    IResourceBuilder<ParameterResource> cvReadPassword,
    IResourceBuilder<ParameterResource> contactWritePassword,
    IResourceBuilder<ParameterResource> contactReadPassword)
{
    if (databaseName == "learning_write")
    {
        return learningWritePassword;
    }

    if (databaseName == "learning_read")
    {
        return learningReadPassword;
    }

    if (databaseName == "identity_write")
    {
        return identityWritePassword;
    }

    if (databaseName == "news_write")
    {
        return newsWritePassword;
    }

    if (databaseName == "news_read")
    {
        return newsReadPassword;
    }

    if (databaseName == "cv_write")
    {
        return cvWritePassword;
    }

    if (databaseName == "cv_read")
    {
        return cvReadPassword;
    }

    if (databaseName == "contact_write")
    {
        return contactWritePassword;
    }

    if (databaseName == "contact_read")
    {
        return contactReadPassword;
    }

    return DatabasePassword(builder, databaseName);
}

static string PasswordEnvironment(string databaseName)
{
    return databaseName.ToUpperInvariant() + "_PASSWORD";
}

static IResourceBuilder<ParameterResource> DatabasePassword(IDistributedApplicationBuilder builder, string databaseName)
{
    string parameterName = databaseName.Replace('_', '-') + "-password";
    ParameterResource password = ParameterResourceBuilderExtensions.CreateDefaultPasswordParameter(
        builder,
        parameterName,
        special: false);
    return builder.CreateResourceBuilder(password);
}

static void MountReadOnly(Service service, string source, string target)
{
    service.AddVolume(new Volume
    {
        Name = source,
        Type = "bind",
        Source = source,
        Target = target,
        ReadOnly = true,
    });
}