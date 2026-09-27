# User Secrets

Execute na raiz do repositório. Substitua `SENHA_DO_REDIS` pela senha definida no serviço Redis de `Infrastructure/docker-compose.yml`.

```powershell
$project = "Geekhub.EventHandler/Geekhub.EventHandler/Geekhub.EventHandler.csproj"

dotnet user-secrets set "RedisAdapterOptions:Configuration" "localhost:6379,password=SENHA_DO_REDIS" --project $project
dotnet user-secrets set "KafkaAdapterOptions:BootstrapServers" "localhost:9092" --project $project
dotnet user-secrets set "KafkaAdapterOptions:GroupId" "geekhub-event-handler" --project $project
dotnet user-secrets set "EmailAdapterOptions:Host" "localhost" --project $project
dotnet user-secrets set "EmailAdapterOptions:Port" "1025" --project $project
dotnet user-secrets set "EmailAdapterOptions:FromAddress" "noreply@geekhub.local" --project $project
dotnet user-secrets set "EmailAdapterOptions:FromName" "Geekhub" --project $project
```
