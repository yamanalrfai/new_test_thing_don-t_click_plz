using System;
using System.Collections.Generic;
using System.Text;

namespace SafeDrive.Core.Exceptions;

public class InvalidFileException(string message) : Exception(message);
