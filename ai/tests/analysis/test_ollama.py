import httpx
import pytest

from app.analysis.ollama import ModelBadResponse, ModelTimeout, ModelUnavailable, OllamaModel


def model(handler):
    return OllamaModel("http://ollama:11434", "qwen3:1.7b", num_ctx=8192, num_predict=512, num_thread=None,
                       keep_alive="5m", transport=httpx.MockTransport(handler))


def answer(content, **extra):
    return httpx.Response(200, json={"message": {"content": content}, **extra})


async def test_sends_a_schema_constrained_request_without_thinking_and_strips_think_blocks():
    seen = {}

    def handler(request):
        seen.update(__import__("json").loads(request.content))
        return answer('<think>hmm</think>{"category": "Invoice"}')

    assert await model(handler).chat([{"role": "user", "content": "x"}], {"type": "object"}) == '{"category": "Invoice"}'
    assert (seen["think"], seen["format"], seen["options"]["temperature"]) == (False, {"type": "object"}, 0)


@pytest.mark.parametrize(("response", "error"), [
    (httpx.Response(404, json={}), ModelUnavailable),
    (httpx.Response(500, json={}), ModelUnavailable),
    (httpx.Response(400, json={}), ModelBadResponse),
    (answer("{}", done_reason="length"), ModelBadResponse),
    (answer("   "), ModelBadResponse),
])
async def test_runtime_answers_map_to_model_errors(response, error):
    with pytest.raises(error):
        await model(lambda _: response).chat([], {})


async def test_timeouts_and_connection_errors_are_reported():
    def slow(_):
        raise httpx.ReadTimeout("slow")

    def down(_):
        raise httpx.ConnectError("down")

    with pytest.raises(ModelTimeout):
        await model(slow).chat([], {})
    with pytest.raises(ModelUnavailable):
        await model(down).chat([], {})


async def test_ready_only_when_the_model_is_pulled():
    assert await model(lambda _: httpx.Response(200, json={"models": [{"name": "qwen3:1.7b"}]})).is_ready()
    assert not await model(lambda _: httpx.Response(200, json={"models": []})).is_ready()
