namespace CSharpV.Analyzers.Test;

using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using CSharpV.Cawd.Interface;

// Takes the place of the CAWD compiler, with its mutex and its first pipe, to answer the verification of one project.
internal sealed class FakeCompiler : IDisposable
{
    #region Init
    public FakeCompiler(string projectPath, VerificationResult result)
    {
        ProjectPath = projectPath;
        Result = result;
        CompilerMutex = CompilerLifeCycle.CreateCompilerMutex(out bool IsCreated);
        IsOwner = IsCreated;
    }
    #endregion

    #region Properties
    // False if a CAWD compiler is already running: its pipes cannot be used.
    public bool IsOwner { get; }
    #endregion

    // Answers the request of the project, and returns when the client has disconnected. Other clients, such as the analyzer running in an IDE, are disconnected without an answer.
    public async Task AnswerAsync(CancellationToken cancellationToken)
    {
        bool IsAnswered = false;

        while (!IsAnswered)
        {
            using NamedPipeServerStream Pipe = new(PipeFormat.GetPipeName(0), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly, Constants.PipeSize, Constants.PipeSize);
            await Pipe.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

            BufferBlock Request = await ReadRequestAsync(Pipe, cancellationToken).ConfigureAwait(false);

            if (IsRequestOfProject(Request))
            {
                await WriteResultAsync(Pipe, Request, cancellationToken).ConfigureAwait(false);
                await WaitForDisconnectAsync(Pipe, cancellationToken).ConfigureAwait(false);
                IsAnswered = true;
            }
        }
    }

    public void Dispose()
        => CompilerMutex.Dispose();

    private static async Task<BufferBlock> ReadRequestAsync(Stream pipe, CancellationToken cancellationToken)
    {
        try
        {
            byte[] Header = new byte[Constants.FrameHeaderSize];
            await pipe.ReadExactlyAsync(Header, cancellationToken).ConfigureAwait(false);

            if (!DataExchange.TryGetFrameLength(Header, isRequest: true, out int Length))
                return BufferBlock.Default;

            byte[] Frame = new byte[Constants.FrameHeaderSize + Length];
            Header.CopyTo(Frame, 0);
            await pipe.ReadExactlyAsync(Frame.AsMemory(Constants.FrameHeaderSize), cancellationToken).ConfigureAwait(false);

            return DataExchange.ToBufferBlock(Frame);
        }
        catch (IOException)
        {
            return BufferBlock.Default;
        }
    }

    private static async Task WaitForDisconnectAsync(Stream pipe, CancellationToken cancellationToken)
    {
        byte[] Buffer = new byte[1];

        try
        {
            while (await pipe.ReadAsync(Buffer, cancellationToken).ConfigureAwait(false) > 0)
            {
            }
        }
        catch (IOException)
        {
        }
    }

    private bool IsRequestOfProject(BufferBlock request)
    {
        try
        {
            return Serializer.DeserializeCodeBase(request.Data).Projects[0].ProjectFilePath == ProjectPath;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private async Task WriteResultAsync(Stream pipe, BufferBlock request, CancellationToken cancellationToken)
    {
        byte[] ResultBytes = DataExchange.GetVerificationResultBytes(Result with { CompilationId = request.CompilationId }, truncate: false);
        byte[] ReadyBytes = [.. DataExchange.GetNotificationBytes(Notification.Ready), .. ResultBytes];

        await pipe.WriteAsync(DataExchange.GetNotificationBytes(Notification.Received), cancellationToken).ConfigureAwait(false);
        await pipe.WriteAsync(ReadyBytes, cancellationToken).ConfigureAwait(false);
        await pipe.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private readonly string ProjectPath;
    private readonly VerificationResult Result;
    private readonly Mutex CompilerMutex;
}
