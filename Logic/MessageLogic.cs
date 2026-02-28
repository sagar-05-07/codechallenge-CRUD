using CodeChallenge.Api.Models;
using CodeChallenge.Api.Repositories;

namespace CodeChallenge.Api.Logic;

public class MessageLogic : IMessageLogic
{
    private readonly IMessageRepository _repository;

    public MessageLogic(IMessageRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<Message>> GetAllMessagesAsync(Guid organizationId)
    {
        return await _repository.GetAllByOrganizationAsync(organizationId);
    }

    public async Task<Message?> GetMessageAsync(Guid organizationId, Guid id)
    {
        return await _repository.GetByIdAsync(organizationId, id);
    }

    public async Task<Result> CreateMessageAsync(Guid organizationId, CreateMessageRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Title) ||
            request.Title.Length < 3 ||
            request.Title.Length > 200)
        {
            errors["Title"] = new[] { "Title must be between 3 and 200 characters." };
        }

        if (request.Content.Length < 10 || request.Content.Length > 1000)
        {
            errors["Content"] = new[] { "Content must be between 10 and 1000 characters." };
        }

        if (errors.Any())
            return new ValidationError(errors);

        var existing = await _repository.GetByTitleAsync(organizationId, request.Title);
        if (existing != null)
            return new Conflict("Message title must be unique per organization.");

        var message = new Message
        {
            OrganizationId = organizationId,
            Title = request.Title,
            Content = request.Content,
            IsActive = true
        };

        var created = await _repository.CreateAsync(message);
        return new Created<Message>(created);
    }

    public async Task<Result> UpdateMessageAsync(Guid organizationId, Guid id, UpdateMessageRequest request)
    {
        var message = await _repository.GetByIdAsync(organizationId, id);

        if (message == null)
            return new NotFound("Message not found.");

        if (!message.IsActive)
        {
            return new ValidationError(new Dictionary<string, string[]>
            {
                { "IsActive", new[] { "Inactive messages cannot be updated." } }
            });
        }

        message.Title = request.Title;
        message.Content = request.Content;
        message.IsActive = request.IsActive;

        await _repository.UpdateAsync(message);
        return new Updated();
    }

    public async Task<Result> DeleteMessageAsync(Guid organizationId, Guid id)
    {
        var message = await _repository.GetByIdAsync(organizationId, id);

        if (message == null)
            return new NotFound("Message not found.");

        if (!message.IsActive)
        {
            return new ValidationError(new Dictionary<string, string[]>
            {
                { "IsActive", new[] { "Inactive messages cannot be deleted." } }
            });
        }

        await _repository.DeleteAsync(organizationId, id);
        return new Deleted();
    }
}