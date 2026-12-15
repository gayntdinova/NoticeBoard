namespace NoticeBoard.Application.Dto.Responses;

public record SystemInfoResponse(
    string BackendVersion,
    string ReplicaId);
