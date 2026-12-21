import socket
import unittest

from checks import check_tcp, read_ping_output


class PingOutputTests(unittest.TestCase):
    def test_normal_reply(self):
        text = "Reply from 192.168.1.1: bytes=32 time=12ms TTL=64"
        self.assertEqual(read_ping_output(text), (True, 12, None))

    def test_reply_under_one_ms(self):
        text = "Reply from 127.0.0.1: bytes=32 time<1ms TTL=128"
        self.assertEqual(read_ping_output(text), (True, 1, None))

    def test_linux_reply(self):
        text = "64 bytes from 1.1.1.1: icmp_seq=1 ttl=57 time=9.84 ms"
        self.assertEqual(read_ping_output(text), (True, 9, None))

    def test_unreachable_is_a_failure(self):
        text = "Reply from 192.168.1.5: Destination host unreachable."
        self.assertEqual(read_ping_output(text), (False, None, "No reply"))

    def test_timeout_is_a_failure(self):
        self.assertFalse(read_ping_output("Request timed out.")[0])


class TcpTests(unittest.TestCase):
    def test_open_then_closed_port(self):
        with socket.create_server(("127.0.0.1", 0)) as server:
            target = f"127.0.0.1:{server.getsockname()[1]}"
            success, ms, error = check_tcp(target)
            self.assertTrue(success)
            self.assertIsNotNone(ms)
            self.assertIsNone(error)

        # The server is gone now, so the same port should fail
        self.assertFalse(check_tcp(target)[0])


if __name__ == "__main__":
    unittest.main()
