"""What several files of tests need."""

import pytest

import assets


@pytest.fixture(scope="session")
def files() -> assets.Files:
    """The game's own files, read once."""
    return assets.Files()
