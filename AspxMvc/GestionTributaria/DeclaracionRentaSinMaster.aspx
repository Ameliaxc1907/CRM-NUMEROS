<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="DeclaracionRentaSinMaster.aspx.cs" Inherits="AspxMvc.GestionTributaria.DeclaracionRentaSinMaster" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title></title>
    <style>
        <!-- table {
            mso-displayed-decimal-separator: "\.";
            mso-displayed-thousand-separator: "\,";
        }

        @page {
            mso-header-data: "";
            mso-footer-data: "";
            margin: 0.75in 0.7in 0.75in 0.7in;
            mso-header-margin: 0.3in;
            mso-footer-margin: 0.3in;
            mso-page-orientation: Portrait;
        }

        tr {
            mso-height-source: auto;
            mso-ruby-visibility: none;
        }

        col {
            mso-width-source: auto;
            mso-ruby-visibility: none;
        }

        br {
            mso-data-placement: same-cell;
        }

        ruby {
            ruby-align: left;
        }

        .style0 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: auto;
            mso-pattern: auto;
            color: #000000;
            font-size: 11pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
            mso-style-name: Normal;
            mso-style-id: 0;
        }

        td {
            mso-style-parent: style0;
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: auto;
            mso-pattern: auto;
            color: #000000;
            font-size: 11pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
            mso-ignore: padding;
        }

        .x15 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: auto;
            mso-pattern: auto;
            color: #000000;
            font-size: 11pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
        }

        .x28 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: 'Calibri',sans-serif;
            border-top: 4px double #BFBFBF;
            border-right: 4px double #BFBFBF;
            border-bottom: 4px double #BFBFBF;
            border-left: 4px double #BFBFBF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x29 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #44546A;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x30 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #44546A;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x31 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #ADB9CA;
            mso-pattern: auto none;
            color: #000000;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x32 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x33 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x34 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x35 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x36 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x37 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x38 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x39 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x40 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x41 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x42 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x43 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x44 {
            mso-number-format: '0%';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x45 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: none;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x46 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x47 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x48 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x49 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #BFBFBF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x50 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #BFBFBF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x51 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: none;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x52 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x53 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
        }

        .x54 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: italic;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x55 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x56 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x57 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x58 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x59 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: 1px solid #FFFFFF;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x60 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x61 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x62 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x63 {
            mso-number-format: General;
            text-align: left;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x64 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-right: none;
            border-bottom: none;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x65 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: none;
            border-right: none;
            border-bottom: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x66 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: none;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x67 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: none;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x68 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: left;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: none;
            border-bottom: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x69 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: left;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-bottom: 4px double #D9D9D9;
            border-left: none;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x70 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: none;
            border-right: 4px double #D9D9D9;
            border-bottom: none;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x71 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: none;
            border-right: none;
            border-bottom: none;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .x72 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 16pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
        }

        .x73 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: left;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #3333FF;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x74 {
            mso-number-format: General;
            text-align: left;
            vertical-align: top;
            white-space: normal;
            word-wrap: break-word;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x75 {
            mso-number-format: General;
            text-align: left;
            vertical-align: bottom;
            white-space: normal;
            word-wrap: break-word;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .x76 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #98A8BD;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 10pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked visible;
        }

        .auto-style1 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .auto-style2 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
        }

        .auto-style3 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style4 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style6 {
            mso-number-format: General;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
        }

        .auto-style7 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 15pt;
        }

        .auto-style8 {
            border: 1px solid #FFFFFF;
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 15pt;
        }

        .auto-style9 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 15pt;
        }

        .auto-style11 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #44546A;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 15pt;
        }

        .auto-style12 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 15pt;
            overflow: hidden;
        }

        .auto-style13 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 15pt;
        }

        .auto-style14 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #44546A;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 14.25pt;
        }

        .auto-style15 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #44546A;
            mso-pattern: auto none;
            color: #FFFFFF;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 14pt;
        }

        .auto-style17 {
            mso-number-format: General;
            text-align: left;
            vertical-align: bottom;
            white-space: normal;
            word-wrap: break-word;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 16pt;
        }

        .auto-style18 {
            border: 1px solid #FFFFFF;
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            color: #2F0DBF;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 16pt;
        }

        .auto-style19 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 16pt;
        }

        .auto-style20 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 16pt;

        }

        .auto-style21 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            overflow: hidden;
            height: 18pt;
        }

        .auto-style22 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 18pt;
            border-right-style: none;
            border-right-color: inherit;
            border-right-width: medium;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style23 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
            height: 18pt;
        }

        .auto-style24 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 18pt;
        }

        .auto-style25 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            overflow: hidden;
            height: 14pt;
        }

        .auto-style26 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 14pt;
            border-right-style: none;
            border-right-color: inherit;
            border-right-width: medium;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style27 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
            height: 14pt;
        }

        .auto-style28 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 14pt;
        }

        .auto-style31 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
            height: 15pt;
        }

        .auto-style32 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            overflow: hidden;
            height: 15pt;
        }

        .auto-style33 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 15pt;
            border-right-style: none;
            border-right-color: inherit;
            border-right-width: medium;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style34 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            overflow: hidden;
            height: 17pt;
        }

        .auto-style35 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #B4C7E7;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 1px solid #FFFFFF;
            border-left: 1px solid #FFFFFF;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            height: 17pt;
            border-right-style: none;
            border-right-color: inherit;
            border-right-width: medium;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
        }

        .auto-style36 {
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: right;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            border-top: 4px double #D9D9D9;
            border-right: 4px double #D9D9D9;
            border-left: 4px double #D9D9D9;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;
            border-bottom-style: none;
            border-bottom-color: inherit;
            border-bottom-width: medium;
            height: 17pt;
        }

        .auto-style37 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 17pt;
        }

        .auto-style38 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;

        }

        .auto-style39 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;

        }

        .auto-style40 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;

        }

        .auto-style41 {
            border: 4px double #D9D9D9;
            mso-number-format: '_ * \#\,\#\#0\.00_ \;_ * \\-\#\,\#\#0\.00_ \;_ * \0022-\0022??_ \;_ \@_ ';
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFCC66;
            mso-pattern: auto none;
            font-size: 8pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-diagonal-down: none;
            mso-diagonal-up: none;
            mso-protection: locked hidden;

        }

        .auto-style42 {
            mso-number-format: General;
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
            background: #ADB9CA;
            mso-pattern: auto none;
            color: #000000;
            font-size: 8pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;

        }

        .auto-style43 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #BFBFBF;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;

        }

        .auto-style44 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 14pt;
        }

        .auto-style45 {
            mso-number-format: General;
            text-align: center;
            vertical-align: bottom;
            white-space: nowrap;
            background: #FFFFFF;
            mso-pattern: auto none;
            font-size: 9pt;
            font-weight: 700;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;
            height: 14pt;
        }

        .auto-style46 {
            mso-number-format: General;
            text-align: general;
            vertical-align: bottom;
            white-space: nowrap;
            background: #F2F2F2;
            mso-pattern: auto none;
            color: #000000;
            font-size: 9pt;
            font-weight: 400;
            font-style: normal;
            font-family: Calibri,sans-serif;
            mso-protection: locked hidden;

            height: 14pt;
        }
        -->
        html, body {
            margin: 0;
            padding: 0;
            background-color: #f8fafc;
            overflow-x: auto;
        }

        #form1 {
            width: 100%;
            display: flex;
            flex-direction: column;
            align-items: center;
            padding: 15px 10px;
            box-sizing: border-box;
        }

        .declaracion-tabla-contenedor {
            width: 100%;
            max-width: 1120px;
            margin: 0 auto;
            background: #ffffff;
            border: 1px solid #dbe4ef;
            border-radius: 8px;
            box-shadow: 0 4px 16px rgba(15, 23, 42, 0.05);
            padding: 15px 20px;
            box-sizing: border-box;
            overflow-x: auto;
        }

        .declaracion-tabla-principal {
            border-collapse: collapse;
            width: 100%;
            margin: 0 auto;
            font-family: Calibri, 'Segoe UI', sans-serif;
        }

        /* =========================================================
           MODAL INSTITUCIONAL - AVISO SALDO A FAVOR EN RENTA
           ========================================================= */
        .modal-saldo-backdrop {
            position: fixed;
            inset: 0;
            z-index: 999998;
            background: rgba(15, 23, 42, 0.65);
            backdrop-filter: blur(3px);
        }

        .modal-saldo-card {
            position: fixed;
            top: 50%;
            left: 50%;
            z-index: 999999;
            transform: translate(-50%, -50%);
            width: min(560px, calc(100vw - 32px));
            max-height: calc(100vh - 32px);
            overflow: auto;
            background: #ffffff;
            border: 1px solid #bfdbfe;
            border-radius: 16px;
            box-shadow: 0 24px 70px rgba(15, 23, 42, 0.32);
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            box-sizing: border-box;
        }

        .modal-saldo-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 18px 22px;
            background: linear-gradient(135deg, #0f172a, #0c4a6e);
            color: #ffffff;
            border-bottom: 2px solid #0284c7;
            border-radius: 15px 15px 0 0;
        }

        .modal-saldo-title {
            font-size: 1.15rem;
            font-weight: 700;
            margin: 0;
            color: #ffffff;
        }

        .modal-saldo-badge {
            background: #0284c7;
            color: #ffffff;
            font-size: 0.72rem;
            font-weight: 700;
            padding: 3px 8px;
            border-radius: 6px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }

        .modal-saldo-body {
            padding: 22px 24px;
            color: #334155;
            font-size: 0.95rem;
            line-height: 1.55;
        }

        .modal-saldo-monto-box {
            margin: 16px 0;
            padding: 16px 20px;
            background: linear-gradient(135deg, #f0f9ff, #e0f2fe);
            border: 1px solid #bae6fd;
            border-radius: 10px;
            text-align: center;
        }

        .modal-saldo-monto-label {
            display: block;
            font-size: 0.8rem;
            font-weight: 700;
            color: #0369a1;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            margin-bottom: 4px;
        }

        .modal-saldo-monto-valor {
            display: block;
            font-size: 1.75rem;
            font-weight: 800;
            color: #0c4a6e;
        }

        .modal-saldo-info-box {
            margin: 14px 0 0;
            padding: 12px 16px;
            background: #f8fafc;
            border-left: 4px solid #0284c7;
            border-radius: 0 8px 8px 0;
            font-size: 0.86rem;
            color: #475569;
        }

        .modal-saldo-footer {
            display: flex;
            justify-content: flex-end;
            align-items: center;
            gap: 12px;
            padding: 16px 24px;
            border-top: 1px solid #e2e8f0;
            background: #f8fafc;
            border-radius: 0 0 15px 15px;
        }

        .btn-saldo-primary {
            background: #0284c7;
            color: #ffffff;
            border: 1px solid #0284c7;
            padding: 9px 18px;
            border-radius: 8px;
            font-size: 0.88rem;
            font-weight: 700;
            cursor: pointer;
            text-decoration: none;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            transition: background-color 0.15s, border-color 0.15s;
        }

        .btn-saldo-primary:hover {
            background: #0369a1;
            border-color: #0369a1;
            color: #ffffff;
        }

        .btn-saldo-secondary {
            background: #ffffff;
            color: #475569;
            border: 1px solid #cbd5e1;
            padding: 9px 18px;
            border-radius: 8px;
            font-size: 0.88rem;
            font-weight: 600;
            cursor: pointer;
            text-decoration: none;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            transition: background-color 0.15s;
        }

        .btn-saldo-secondary:hover {
            background: #f1f5f9;
            color: #1e293b;
        }

        .modal-saldo-alert-ok {
            padding: 12px 16px;
            background: #ecfdf5;
            border: 1px solid #86efac;
            border-radius: 8px;
            color: #166534;
            font-size: 0.88rem;
            font-weight: 600;
            margin-bottom: 12px;
            line-height: 1.5;
        }

        .modal-saldo-alert-info {
            padding: 12px 16px;
            background: #eff6ff;
            border: 1px solid #bfdbfe;
            border-radius: 8px;
            color: #1e40af;
            font-size: 0.88rem;
            font-weight: 600;
            margin-bottom: 12px;
            line-height: 1.5;
        }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <asp:Panel ID="pnlAvisoSaldoFavor" runat="server" Visible="false">
            <div class="modal-saldo-backdrop"></div>
            <div class="modal-saldo-card">
                <div class="modal-saldo-header">
                    <h3 class="modal-saldo-title">
                        Gesti&oacute;n de Reclamo - Servicio al Cliente
                    </h3>
                    <span class="modal-saldo-badge">Declaraci&oacute;n Renta</span>
                </div>
                <div class="modal-saldo-body">
                    <asp:Panel ID="pnlAvisoMensajeNormal" runat="server">
                        <p style="margin: 0 0 10px; font-weight: 600; color: #1e293b;">
                            Saldo a favor detectado. Tarea de llamada asignada a Servicio al Cliente:
                        </p>
                        <div class="modal-saldo-monto-box">
                            <span class="modal-saldo-monto-label">Saldo a Favor Estimado (Casilla 869)</span>
                            <span class="modal-saldo-monto-valor">
                                <asp:Label ID="lblMontoSaldoFavor" runat="server"></asp:Label>
                            </span>
                        </div>
                        <div class="modal-saldo-meta-box" style="background:#f8fafc; border:1px solid #e2e8f0; border-radius:6px; padding:10px 12px; margin-bottom:12px; font-size:0.875rem; color:#334155; line-height: 1.6;">
                            <div><strong>Cliente:</strong> <asp:Label ID="lblInfoCliente" runat="server"></asp:Label></div>
                            <div><strong>Identificaci&oacute;n:</strong> <asp:Label ID="lblInfoRuc" runat="server"></asp:Label></div>
                            <div><strong>Ejercicio Fiscal:</strong> <asp:Label ID="lblInfoAnio" runat="server"></asp:Label></div>
                            <div><strong>Responsable Servicio al Cliente:</strong> <asp:Label ID="lblInfoResponsable" runat="server"></asp:Label></div>
                            <div><strong>Estado Tarea:</strong> <asp:Label ID="lblInfoEstadoTarea" runat="server"></asp:Label></div>
                        </div>

                        <asp:Panel ID="pnlFormularioDecision" runat="server">
                            <label style="display:block; margin-bottom:4px; font-weight:600; font-size:0.85rem; color:#1e293b;">
                                Resultado de la llamada con el cliente:
                            </label>
                            <asp:TextBox ID="txtObservacionesLlamada" runat="server" TextMode="MultiLine" Rows="2" placeholder="Observaciones de la llamada (opcional)..." style="width:100%; box-sizing:border-box; margin-bottom:12px; padding:6px 8px; border:1px solid #cbd5e1; border-radius:4px; font-size:0.85rem; resize:vertical;"></asp:TextBox>
                        </asp:Panel>
                    </asp:Panel>

                    <asp:Panel ID="pnlAvisoReclamoExistente" runat="server" Visible="false">
                        <div class="modal-saldo-alert-info">
                            <asp:Literal ID="litMensajeReclamoExistente" runat="server"></asp:Literal>
                        </div>
                        <p style="margin: 8px 0 0; color: #475569; font-size: 0.9rem;">
                            Ya existe un tr&aacute;mite activo registrado para este cliente y ejercicio fiscal. Puede consultar y dar seguimiento a la orden existente.
                        </p>
                    </asp:Panel>

                    <asp:Panel ID="pnlAvisoResultadoExito" runat="server" Visible="false">
                        <div class="modal-saldo-alert-ok">
                            <asp:Literal ID="litMensajeExito" runat="server"></asp:Literal>
                        </div>
                    </asp:Panel>

                    <asp:Panel ID="pnlAvisoResultadoRechazo" runat="server" Visible="false">
                        <div class="modal-saldo-alert-warning" style="background:#fffbeb; color:#92400e; border:1px solid #fde68a; border-radius:6px; padding:10px 12px; font-size:0.875rem; margin-bottom:12px;">
                            <asp:Literal ID="litMensajeRechazo" runat="server"></asp:Literal>
                        </div>
                    </asp:Panel>

                    <asp:Panel ID="pnlAvisoResultadoError" runat="server" Visible="false">
                        <div class="modal-saldo-alert-danger" style="background:#fef2f2; color:#991b1b; border:1px solid #fecaca; border-radius:6px; padding:10px 12px; font-size:0.875rem; margin-bottom:12px;">
                            <asp:Literal ID="litMensajeError" runat="server"></asp:Literal>
                        </div>
                    </asp:Panel>
                </div>
                <div class="modal-saldo-footer">
                    <asp:Button ID="btnClienteAcepta" runat="server" Text="Cliente acepta (Iniciar reclamo)" CssClass="btn-saldo-primary" OnClick="btnClienteAcepta_Click" />
                    <asp:Button ID="btnClienteRechaza" runat="server" Text="Cliente rechaza" OnClick="btnClienteRechaza_Click" style="background:#ef4444; color:#fff; border:none; padding:8px 14px; border-radius:6px; font-weight:600; cursor:pointer;" />
                    <asp:Button ID="btnPendienteContacto" runat="server" Text="Pendiente de contacto" OnClick="btnPendienteContacto_Click" style="background:#f59e0b; color:#fff; border:none; padding:8px 14px; border-radius:6px; font-weight:600; cursor:pointer;" />
                    <asp:HyperLink ID="lnkIrEdicionVenta" runat="server" Visible="false" Target="_top" Text="Ir a la Edici&oacute;n de Venta" CssClass="btn-saldo-primary" style="background:#2563eb; color:#fff; padding:8px 14px; border-radius:6px; text-decoration:none; font-weight:600; display:inline-block;"></asp:HyperLink>
                    <asp:HyperLink ID="lnkIrOrdenDevolucion" runat="server" Visible="false" Target="_top" Text="Ir a la Orden de Devoluci&oacute;n" CssClass="btn-saldo-secondary" style="background:#475569; color:#fff; padding:8px 14px; border-radius:6px; text-decoration:none; font-weight:600; display:inline-block; margin-left:6px;"></asp:HyperLink>
                    <asp:Button ID="btnCerrarModal" runat="server" Text="Cerrar aviso" CssClass="btn-saldo-secondary" OnClick="btnCerrarModal_Click" />
                </div>
            </div>
        </asp:Panel>
        <div class="declaracion-tabla-contenedor">
        <table border='0' cellpadding='0' cellspacing='0' class="declaracion-tabla-principal">

            <tr height='28' style='mso-height-source: userset; height: 21pt'>
                <td colspan='10' height='28' class='x72' style='height: 21pt;'>Declaración Borrador Impuesto a la Renta Personas No Obligadas a Llevar Contabilidad</td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x53' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td class='auto-style44'>Periodo</td>
                <td class='auto-style45'>
                    <asp:Label ID="lblAnio" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style44' style='mso-ignore: colspan;'>
                    <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblNumCargas" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblNumPeriodos" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblRegimen" runat="server" Visible="False"></asp:Label>
                </td>
                <td colspan='5' rowspan='2' height='38' class='x76' style='height: 28.5pt;'>
                    <asp:Label ID="lblNombre" runat="server"></asp:Label>
                </td>
                <td class='auto-style46'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='4' height='19' class='x54' style='mso-ignore: colspan; height: 14.25pt;'></td>
                <td class='auto-style38'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td height='19' class='x54' style='height: 14.25pt;'></td>
                <td colspan='2' class='x73'></td>
                <td colspan='7' class='x55' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x55' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x55' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='6' height='19' class='x29' style='mso-ignore: colspan; height: 14.25pt;'>RENTAS GRAVADAS DE TRABAJO Y CAPITAL QUE NO SE REGISTRAN EN CONTABILIDAD</td>
                <td colspan='4' class='x30' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='2' height='19' class='x57' style='mso-ignore: colspan; height: 14.25pt;'>ACTIVIDAD EMPRESARIAL</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x58'>INGRESOS</td>
                <td class='x56'></td>
                <td class='auto-style39'>
                    <div style='margin-left: -10px'>COSTOS Y GASTOS</div>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='7' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>
                    <asp:Label ID="lblIdMovimiento" runat="server" Visible="False"></asp:Label>
                </td>
                <td class='x58'>GRAVADOS</td>
                <td class='x56'></td>
                <td class='auto-style39'>DEDUCIBLES</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Actividad EMPRESARIAL (incluye actividades sujetas a Impuestos Únicos, Régimen Impositivo 
                    para Microempresas</td>
                <td class='x59'>611</td>
                <td class='x28' align='right' x:num='0'>
                    <asp:Label ID="c611" runat="server"></asp:Label>
                    <span style='mso-spacerun: yes;'></span></td>
                <td class='x59'>631</td>
                <td class='auto-style40' align='right' x:num='0'></span>
    <asp:Label ID="c631" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(ejercicio fiscal 2020 y 2021) y Régimen RIMPE a partir del ejercicio fiscal 2022)</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;text-align:right'>
                    <asp:Label ID="lblMensajeRegimen" runat="server" ForeColor="Red"></asp:Label>
                </td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='6' height='19' class='x34' style='mso-ignore: colspan; height: 14.25pt;'>RENTAS GRAVADAS DE TRABAJO Y CAPITAL QUE NO SE REGISTRAN EN CONTABILIDAD</td>
                <td colspan='4' class='x34' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='2' height='19' class='x57' style='mso-ignore: colspan; height: 14.25pt;'>ACTIVIDAD NO EMPRESARIAL</td>
                <td colspan='8' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='7' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
                <td class='x58'>INGRESOS</td>
                <td class='x56'></td>
                <td class='auto-style39'>
                    <div style='margin-left: -10px'>COSTOS Y GASTOS</div>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='7' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
                <td class='x58'>GRAVADOS</td>
                <td class='x56'></td>
                <td class='auto-style39'>DEDUCIBLES</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Libre ejercicio profersional</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>612</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c612" runat="server"></asp:Label>
                </td>
                <td class='x32'>632</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c632" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Ocupacion Liberal (incluye exclusivamente profesionales, comisonistas, agentes, 
                    representantes, artistas</td>
                <td class='x32'>613</td>
                <td class='x33' align='right' x:num='15000'>
                    <asp:Label ID="c613" runat="server"></asp:Label>
                </td>
                <td class='x32'>633</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c633" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>y artesanos calificados por los organismos publicos pertinentes)</td>
                <td colspan='6' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
                <td class='x58'>AVALUO</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Arriendo de bienes inmuebles</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>604</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c604" runat="server"></asp:Label>
                </td>
                <td class='x32'>614</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c614" runat="server"></asp:Label>
                </td>
                <td class='x32'>634</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c634" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Arriendo de otros activos</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>605</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c605" runat="server"></asp:Label>
                </td>
                <td class='x32'>615</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c615" runat="server"></asp:Label>
                </td>
                <td class='x32'>635</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c635" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Rentas agricolas (distinta a la actividad sujeta al Impuesto Único)</td>
                <td class='x32'>606</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c606" runat="server"></asp:Label>
                </td>
                <td class='x32'>616</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c616" runat="server"></asp:Label>
                </td>
                <td class='x32'>636</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c636" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Regalías</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>617</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c617" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Rendimientos financieros</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>618</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c618" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>Dividendos recibidos desde sociedades residentes o establecidas en Ecuador</td>
                <td class='x32'>619</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c619" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Dividendos recibidos desde sociedades NO residentes o establecidas en Ecuador</td>
                <td class='x56'></td>
                <td class='x32'>620</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c620" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Otras rentas locales no registradas en casilleros anteriores de esta sección</td>
                <td class='x56'></td>
                <td class='x32'>622</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c622" runat="server"></asp:Label>
                </td>
                <td class='x32'>642</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c642" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Otras rentas del exterior no registradas en casilleros anteriores de esta sección</td>
                <td class='x56'></td>
                <td class='x32'>623</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c623" runat="server"></asp:Label>
                </td>
                <td class='x32'>643</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c643" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SUBTOTAL ACTIVIDAD EMPRESARIAL Y NO EMPRESARIAL</td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x36'>659</td>
                <td class='x37' align='right' x:num='15000'>
                    <asp:Label ID="c659" runat="server"></asp:Label>
                </td>
                <td class='x38'>669</td>
                <td class='auto-style41' align='right' x:num='0'>
                    <asp:Label ID="c669" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>

            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x29' style='mso-ignore: colspan; height: 15pt;'>INFORMACIÓN ACTIVIDADES SUJETOS AL RÉGIMEN IMPOSITIVO PARA MICROEMPRESAS / 
    <br />
                    RÉGIMEN RIMPE QUE NO SE REGISTRAN EN CONTABILIDAD</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Ingresos gravados sujetos al Régimen Impositivo para Microempresas 
                    (ejercicio fiscal 2020 y 2021) /</td>
                <td class='x39'>765</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c765" runat="server"></asp:Label>
                </td>
                <td class='x32'>766</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c766" runat="server"></asp:Label>
                </td>
            </tr>

            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='auto-style12' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>

            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='auto-style11' style='mso-ignore: colspan;'>REGIMEN ESPECIALES DE IMPUESTOS</td>
            </tr>

            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Actividad bananera sujeta a impuesto a la renta único (informativo)</td>
                <td class='x56'></td>
                <td class='x32'>671</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c671" runat="server"></asp:Label>
                </td>
                <td class='x32'>672</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c672" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x74' style='height: 15pt;'>Actividad sector palmicultor sujeta a impuesto a la renta único 
                    (informativo) (ejercicios fiscales
2018 y 2019) / Actividad 
                    agropecuaria sujeta a impuesto a la renta único producción y
                    comercialización local (informativo) (ejercicio fiscal 2020 y siguientes)</td>
                <td class='x39'>673</td>
                <td class='x40' align='right' x:num='0'>
                    <asp:Label ID="c673" runat="server"></asp:Label>
                </td>
                <td class='x32'>674</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c674" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x74' style='height: 15pt;'><span data-teams="true">Actividad agropecuaria sujeta a Impuesto a la Renta Único -&nbsp;
                    exportación (informativo) (ejercicio fiscal 2020 y siguientes)</span></td>
                <td class='x39'>6731</td>
                <td class='x40' align='right' x:num='0'>
                    <asp:Label ID="c6731" runat="server"></asp:Label>
                </td>
                <td class='x32'>6741</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c6741" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x75' style='height: 15pt;'>Enajenación de derechos representativos de capital desde el 21 
                    de agosto de 2018 sujeto a 
                    impuesto a la renta único no registradas en la contabilidad (informativo)</td>
                <td class='x32'>675</td>
                <td class='x40' align='right' x:num='0'>
                    <asp:Label ID="c675" runat="server"></asp:Label>
                </td>
                <td class='x32'>676</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c676" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x75' style='height: 15pt;'>Por operaciones de pronósticos deportivos (gastos no incluye
                    premios pagados)</td>
                <td class='x32'>651</td>
                <td class='x40' align='right' x:num='0'>
                    <asp:Label ID="c651" runat="server"></asp:Label>
                </td>
                <td class='x32'>652</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c652" runat="server"></asp:Label>
                </td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style17'>Premis pagados por operaciones de pronósticos deportivos</td>
                <td class='auto-style18'></td>
                <td class='auto-style19' align='right' x:num='0'></td>
                <td class='auto-style18'>653</td>
                <td class='auto-style20' align='right' x:num='0'>
                    <asp:Label ID="c653" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>&nbsp;</td>
                <td class='x32'>&nbsp;</td>
                <td class='x40' align='right' x:num='0'>&nbsp;</td>
                <td class='x32'>&nbsp;</td>
                <td class='auto-style40' align='right' x:num='0'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='8' height='20' class='auto-style13' style='mso-ignore: colspan;'>RENTA IMPONIBLE ANTES DE INGRESOS POR TRABAJO EN RELACIÓN DE DEPENDENCIA</td>
                <td class='x39'>749</td>
                <td class='auto-style41' align='right' x:num='15000'>
                    <asp:Label ID="c749" runat="server"></asp:Label>
                </td>
            </tr>


            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='auto-style11' style='mso-ignore: colspan;'>INFORMACIÓN DE REEMBOLSOS REALIZADOS EN EL EJERCICIO FISCAL CORRESPONDIENTES A SU ACTIVIDAD ECONÓMICA</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Valor cobrado por reembolso como intermediario (informativo)</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>677</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c677" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Pago por reembolso como reembolsante (informativo)</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>678</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:TextBox ID="c678" runat="server" Width="50px" Style="text-align: right"></asp:TextBox>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Pago por reembolso como intermediario (informativo)</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>679</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c679" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>


            <tr style='mso-height-source: userset;'>
                <td colspan='10' class='auto-style15' style='mso-ignore: colspan;'>REGIMEN CFC (COMPAÑIA FORANEA CONTROLADA)</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>755</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c755" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='auto-style14' style='mso-ignore: colspan;'>RENTAS GRAVADAS DE TRABAJO EN RELACIÓN DE DEPENDENCIA</td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='7' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
                <td class='x31'>INGRESOS</td>
                <td class='x56'></td>
                <td class='auto-style42'>GASTOS</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='9' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
                <td class='auto-style42'>DEDUCIBLES</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Sueldos, salarios, indemnizaciones y otros ingresos líquidos del trabajo en relación de 
                        dependencia</td>
                <td class='x32'>741</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c741" runat="server"></asp:Label>
                </td>
                <td class='x32'>751</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c751" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Renta imponible (ingresos - gastos deducibles)</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x32'>759</td>
                <td class='auto-style40' align='right' x:num='0'>
                    <asp:Label ID="c759" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SUBTOTAL BASE GRAVADA</td>
                <td colspan='6' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x36'>769</td>
                <td class='auto-style41' align='right' x:num='15000'>
                    <asp:Label ID="c769" runat="server"></asp:Label>
                </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='auto-style14' style='mso-ignore: colspan;'>GASTOS PERSONALES, OTRAS DEDUCCIONES Y EXONERACIONES APLICABLES AL RÉGIMEN GENERAL</td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='2' height='19' class='x57' style='mso-ignore: colspan; height: 14.25pt;'>GASTOS PERSONALES</td>
                <td colspan='8' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; border-right: 4px double #D9D9D9; height: 15pt;'>Número de cargas familiares en el perdiodo declarado</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>767</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c767" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan; border-right: 4px double #D9D9D9;'>Caras familiares con condición de enfermedades catastróficas raras o&nbsp;huerfanas</td>
                <td class='x41'>768</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c768" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan; border-right: 4px double #D9D9D9;'>Aplica título personal, decucción adicional/rebaja de gastos personales&nbsp;por enfermedades catastróficas raras o huerfanas?</td>
                <td class='x41'>771</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c771" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; border-right: 4px double #D9D9D9; height: 15pt;'>Hace uso de deduccion adicional gastos por enfermedad catastrofica</td>
                <td class='x56'></td>
                <td class='x41'>772</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:TextBox ID="c772" runat="server" Width="50px" Style="text-align: right"></asp:TextBox>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan; border-right: 4px double #D9D9D9;'>Para el ejercicio fiscal declarado es beneficiario de la rebaja por
    gastos personales aplicable al impuesto a la renta causado, para
                        el régimen especial de la provincia de Galápagos</td>
                <td class='x41'>798</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c798" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Gastos personales educacion, arte y cultura</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>773</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c773" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Gastos personales salud</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>774</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c774" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Gastos personales alimentacion</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>775</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c775" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Gastos personales vivienda</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>776</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c776" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Gastos personales vestimenta</td>
                <td class='x41'>777</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c777" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;' colspan="6">Gastos turismo</td>
                <td class='x41'>796</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c796" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>TOTAL GASTOS PERSONALES</td>
                <td colspan='4' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x42'>797</td>
                <td class='x37' align='right' x:num='0'>
                    <asp:Label ID="c797" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">TOTAL OTRAS DEDUCCIONES Y GASTOS PERSONALES APLICABLES AL
    RÉGIMEN GENERAL</span></td>
                <td class='x41'>781</td>
                <td align='right' class='x33' x:num='0'>
                    <asp:Label ID="c781" runat="server"></asp:Label>
                </td>
                <td colspan='2' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Exceso de gastos personales efectuados durante el ejercicio fiscal (que no se
    encuentren registrados en los casilleros anteriores)</span></td>
                <td class='x41'>782</td>
                <td align='right' class='x33' x:num='0'>
                    <asp:Label ID="c782" runat="server"></asp:Label>
                </td>
                <td colspan='2' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x29' style='mso-ignore: colspan; height: 15pt;'>EXONERACIONES ADICIONALES</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Exoneración por tercera edad:</td>
                <td class='x41'>783</td>
                <td class='auto-style1' x:str='NO'>
                    <asp:Label ID="c783" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Exoneración por tercera edad por actividad bananera&nbsp;(informativo)</span></td>
                <td class='x41'>7831</td>
                <td class='auto-style1' x:str='NO'>
                    <asp:Label ID="c7831" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Exoneración por tercera edad por actividad agropecuaria 
    (informativo)</span></td>
                <td class='x41'>7832</td>
                <td class='auto-style1' x:str='NO'>
                    <asp:Label ID="c7832" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Exoneración por tercera edad por Régimen Impositivo para 
    Microempresas /
    Régimen RIMPE (informativo)</span></td>
                <td class='x41'>7833</td>
                <td class='auto-style1' x:str='NO'>
                    <asp:Label ID="c7833" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Exoneración por tercera edad Régimen General(informativo)</span></td>
                <td class='x41'>7834</td>
                <td class='auto-style1' x:str='NO'>
                    <asp:Label ID="c7834" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x29' style='mso-ignore: colspan; height: 15pt;'>EXONERACION POR DISCAPACIDAD</td>
                <td class='auto-style1' x:str='NO'>&nbsp;</td>
                <td class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Tipo de beneficiario</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>784</td>
                <td class='auto-style1'>
                    <asp:Label ID="c784" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Identificacion de la persona que sustituye</td>
                <td class='x41'>785</td>
                <td class='auto-style1'>
                    <asp:Label ID="c785" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Relación con la persona con discapacidad</span></td>
                <td class='x41'>786</td>
                <td class='auto-style1'>
                    <asp:Label ID="c786" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style7' style='mso-ignore: colspan;'><span data-teams="true">Fecha inicio de calificación del sustituto</span></td>
                <td class='auto-style8'>787</td>
                <td class='auto-style9'>
                    <asp:Label ID="c787" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style7' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Número de carnet de discapacidad</span></td>
                <td class='x41'>788</td>
                <td class='auto-style1'>
                    <asp:Label ID="c788" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'><span data-teams="true">Fecha de inicio de vigencia del carnet</span></td>
                <td class='x41'>789</td>
                <td class='auto-style1'>
                    <asp:Label ID="c789" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Porcentaje discapacidad</td>
                <td class='x41'>790</td>
                <td class='x44' align='right' x:num='0'>
                    <asp:Label ID="c790" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Monto de exoneración</td>
                <td class='x41'>791</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c791" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'><span data-teams="true">Exoneración personas con discapacidad
    proporcional por actividad bananera
    (informativo)</span></td>
                <td class='x41'>7911</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c7911" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'><span data-teams="true">Exoneración personas con discapacidad poractividad agropecuaria (informativo)</span></td>
                <td class='x41'>7912</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c7912" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'><span data-teams="true">Exoneración personas con discapacidad por
    Régimen Impositivo para Microempresas /Régimen RIMPE (informativo)</span></td>
                <td class='x41'>7913</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c7913" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'><span data-teams="true">Exoneración personas con discapacidad
    Régimen General (informativo)</span></td>
                <td class='x41'>7914</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c7914" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='auto-style7' style='mso-ignore: colspan;'>Número de identifiación del cónyuge
    o conviviente CI/Pasaporte</td>
                <td class='x45'>792</td>
                <td class='auto-style1'>
                    <asp:Label ID="c792" runat="server"></asp:Label>
                </td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>
                    <br />
                    Apellidos y nombres completos del cónyuge&nbsp;o conviviente</td>
                <td class='x41'>793</td>
                <td class='auto-style1'>
                    <asp:Label ID="c793" runat="server"></asp:Label>
                </td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Monto de exoneración (50% Utilidad atribuible aplicable 
    al régimen general)</td>
                <td class='x41'>794</td>
                <td class='auto-style1'>
                    <asp:Label ID="c794" runat="server"></asp:Label>
                </td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Ingreso atribuible aplicable al Régimen
    Impositivo para
    Microempresas</td>
                <td class='x41'>7942</td>
                <td class='auto-style1'>
                    <asp:Label ID="c7942" runat="server"></asp:Label>
                </td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SUBTOTAL DEDUCCIONES</td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x42'>795</td>
                <td class='auto-style2'>
                    <asp:Label ID="c795" runat="server"></asp:Label>
                </td>
                <td colspan='4' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='5' height='19' class='x29' style='mso-ignore: colspan; height: 14.25pt;'>OTRAS RENTAS EXENTAS QUE NO SE REGISTRAN EN CONTABILIDAD</td>
                <td colspan='5' class='x29' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
                <td class='x31'>IMP. PAGADO</td>
                <td class='x56'></td>
                <td class='x31'>INGRESOS</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Ingresos por loterias, rifas y apuestas</td>
                <td class='x56'></td>
                <td class='x41'>607</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c607" runat="server"></asp:Label>
                </td>
                <td class='x41'>681</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c681" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Herencias, legados donaciones</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>608</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c608" runat="server"></asp:Label>
                </td>
                <td class='x41'>682</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c682" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'><span data-teams="true">Ingresos por premios recibidos de pronósticos deportivos</span></td>
                <td class='x41'>688</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c688" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Pensiones jubilares y/o pensiones alimenticias</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>683</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c683" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Rendimientos financieros exentos</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>684</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c684" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Décimo Tercera, Décima Cuarta Remuneración, Fondos de Reserva y Compensación por 
    Salario digno</td>
                <td class='x41'>685</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c685" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>Bonificación por desahucio e indenminizaciones por despido 
    intempestivo</td>
                <td class='x41'>686</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c686" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>Otros ingresos exentos</td>
                <td class='x41'>687</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c687" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>TOTAL RENTAS EXENTAS</td>
                <td colspan='4' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x42'>689</td>
                <td class='x37' align='right' x:num='0'>
                    <asp:Label ID="c689" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x29' style='mso-ignore: colspan; height: 15pt;'>INFORMACIÓN SOBRE VENTAS ACTIVOS REALIZADAS EN EL EJERCICIO FISCAL (INFORMATIVO)</td>
                <td colspan='4' class='x29' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Valor de ventas de activos del contribuyente realizadas en el ejercicio fiscal que acumuladas 
    superen dos fracciones</td>
                <td class='x41'>690</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c690" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='7' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>básicas desgravadas de Impuesto a la Renta de personas naturales (corresponde al valor de la venta efectuada, no de la utilidad generada)</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='10' height='19' class='x56' style='mso-ignore: colspan; height: 14.25pt;'></td>
            </tr>
            <tr height='19' style='mso-height-source: userset; height: 14.25pt'>
                <td colspan='2' height='19' class='x29' style='mso-ignore: colspan; height: 14.25pt;'>RESUMEN IMPOSITIVO</td>
                <td colspan='8' class='x29' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Base imponible gravada</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>832</td>
                <td class='x33' align='right' x:num='15000'>
                    <asp:Label ID="c832" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Total impuesto causado del Régimen General</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>839</td>
                <td class='x33' align='right' x:num='154.90'>
                    <asp:Label ID="c839" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Impuesto causado del régimen RIMPE - Emprendedores</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>827</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c827" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Rebaja del impuesto causado por gastos personales del periodo</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>828</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c828" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Anticipo pagado</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>840</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c840" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style25' style='mso-ignore: colspan;'>(=) Impuesto a la renta causado mayor al anticipo (hasta periodo 2021) / Impuesto a la renta 
    causado consolidado mayor a la rebaja por gastos personales (periodo 2022 en adelante)</td>
                <td class='auto-style26'>842</td>
                <td class='auto-style27' x:num='154.90' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c842" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style28' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>(=)Crédito Tributario generado por anticipo</td>
                <td class='x41'>843</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c843" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style21' style='mso-ignore: colspan;'>(-) Retenciones en la fuente realizadas en el ejercicio fiscal distintas a las de relación de 
    dependencia, actividades sujetas al Impuesto Único y Régimen Impositivo de Microempresas (ejercicio fiscal 2020 y 2021);
incluye Régimen RIMPE Emprendedor a partir del ejercicio fiscal 2022</td>
                <td class='auto-style22'>845</td>
                <td class='auto-style23' x:num='0' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c845" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style24' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style25' style='mso-ignore: colspan;'>(-) Retenciones en la fuente que le realizaron en el ejercicio fiscal Régimen Impositivo de 
    Microempresas(ejercicio fiscal 2020 y 2021) / Régimen RIMPE Emprendedor a partir del ejercicio fiscal 2022 
    (informativo)</td>
                <td class='auto-style26'>1115</td>
                <td class='auto-style27' x:num='0' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c1115" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style28' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Retenciones en la fuente<span style='mso-spacerun: yes;'> </span>que le realizaron en el ejercicio fiscal 
    en relacion de dependencia</td>
                <td class='x41'>846</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c846" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Crédito Tributario por dividendos</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>847</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c847" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Retenciones por ingresos provenientes del exterior con derecho&nbsp;a crédito tributario</td>
                <td class='x41'>848</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c848" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Anticipo de impuesto a la renta pagado por espectáculos públicos</td>
                <td class='x56'></td>
                <td class='x41'>849</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c849" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Intereses por el anticipo de Impuesto a la Renta pagado voluntariamente</td>
                <td class='x56'>
                    <br />
                </td>
                <td class='x41'>1111</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c1111" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Anticipo de Impuesto a la Renta pagado voluntariamente 
    (ejercicio fiscal 2020 y siguientes)</td>
                <td class='x41'>1112</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c1112" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style25' style='mso-ignore: colspan;'>(-) Crédito tributario por impuesto a la utilidad en la compraventa 
    de predios urbanos pagado
    a Municipios(para actividades de urbanización, lotización y otras similares)</td>
                <td class='auto-style26'>1114</td>
                <td class='auto-style27' x:num='0' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c1114" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style28' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Crédito Tributario de años anteriores</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>850</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c850" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style25' style='mso-ignore: colspan;'>(-) Crédito tributario por ISD en importaciones (listado bienes CPT) que no ha sido solicitada su
devolución a la fecha de la presente declaración</td>
                <td class='auto-style26'>851</td>
                <td class='auto-style27' x:num='0' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c851" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style28' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>(-) Exoneración, reducción y rebaja del Impuesto a la Renta por 
    leyes especiales<br />
                </td>
                <td class='x41'>852</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c852" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>(-) Crédito tributario por aporte patronal a la seguridad social 
    (Ley de alivio financiero)</td>
                <td class='x41'>854</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c854" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SUBOTAL IMPUESTO A PAGAR</td>
                <td colspan='4' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x47'>855</td>
                <td class='x46' align='right' x:num='154.90'>
                    <asp:Label ID="c855" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SUBTOTAL SALDO A FAVOR</td>
                <td colspan='4' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x47'>856</td>
                <td class='x46' align='right' x:num='0'>
                    <asp:Label ID="c856" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x48' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Actividades del sector bananero u otros regímenes impositivos</td>
                <td colspan='6' class='x49' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x63' style='mso-ignore: colspan;'>
                    <br />
                    (+) Impuesto a la Renta Único calculado</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>857</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c857" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'>
                    <br />
                    (-) Retenciones en la fuente por Impuesto a la Renta Único</td>
                <td class='x56'></td>
                <td class='x41'>858</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c858" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Exoneración del impuesto por leyes especiales - 
    bananero (ejercicio 2020 y siguientes)</td>
                <td class='x41'>170</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c170" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'>Crédito Tributario IRU BANANERO (informativo)</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>171</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c171" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'>Impuesto a Pagar IRU BANANERO</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>172</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c172" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Sector productor/cultivador de palma aceitera (ejercicios fiscales 2018 y 2019) / Actividad agropecuaria producción y comercialización local (ejercicio fiscal 2020<br />
                    y siguientes)</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'>(+) Impuesto a la Renta Único calculado</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>859</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c859" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'>
                    <br />
                    (-) Retenciones en la fuente por Impuesto a la Renta Único</td>
                <td class='x56'></td>
                <td class='x41'>860</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c860" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Retenciones de otros regímenes aplicables al IRU 
    agropecuario (ejercicio 2020 y siguientes)</td>
                <td class='x41'>174</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c174" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Exoneración del impuesto por leyes especiales 
    - agropecuario (ejercicio 2020 y siguientes)</td>
                <td class='x41'>175</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c175" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'>Crédito tributario AGROPECUARIO (informativo)</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>176</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c176" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'>Impuesto a pagar IRU AGROPECUARIO</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>177</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c177" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Actividad agropecuaria exportación (ejercicio fiscal 2020 y siguientes)</td>
                <td colspan='5' class='x49' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>
                    <br />
                    (+) Impuesto a la Renta Único Calculado actividad 
    agropecuaria</td>
                <td class='x41'>188</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c188" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'>(-) Retenciones en la fuente por Impuesto a la Renta Único</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>189</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c189" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Retenciones de otros regímenes aplicables al IRU 
                        agropecuario (ejercicio 2020 y siguientes)</td>
                <td class='x41'>190</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c190" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Exoneración del impuesto por leyes especiales 
                        (ejercicio 2020 y siguientes)</td>
                <td class='x41'>191</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c191" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'>Crédito tributario AGROPECUARIO (informativo)</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>192</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c192" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'>Impuesto a pagar IRU AGROPECUARIO</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>193</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c193" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Utilidad en la enajenación de derechos representativos de capital</td>
                <td colspan='5' class='x49' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>
                    <br />
                    (+) Impuesto a la Renta Único</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>861</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c861" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'></td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(-) Crédito tributario para la liquidación del impuesto a la Renta Único</td>
                <td class='x41'>862</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c862" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Premios recibidos de pronósticos deportivos (Usuarios)</td>
                <td colspan='5' class='x49' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>Base imponible</td>
                <td class='x41'>200</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c200" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(+) Impuesto a la Renta Único</td>
                <td class='x41'>180</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c180" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>Retenciones en la fuente que le han efectuado</td>
                <td class='x41'>203</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c203" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56'>Impuesto a Pagar por premios recibidos de pronósticos deportivos Por operaciones de pronósticos deportivos</td>
                <td class='x41'>204</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c204" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
                <td class='x41'>&nbsp;</td>
                <td class='x33' align='right' x:num='0'>&nbsp;</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>Base imponible</td>
                <td class='x41'>205</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c205" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>&nbsp;</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'>(+) Impuesto a la Renta Único declarado</td>
                <td class='x41'>206</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c206" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>IMPUESTO A LA RENTA ÚNICO POR PAGAR</td>
                <td colspan='3' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x47'>863</td>
                <td class='x46' align='right' x:num='0'>
                    <asp:Label ID="c863" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='9' height='20' class='x50' style='mso-ignore: colspan; height: 15pt;'>Actividades del Régimen Impositivo para Microempresas (ejercicio fiscal 2020 y 2021) / Régimen RIMPE ejercicio fiscal 2022 en adelante</td>
                <td class='auto-style43'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>
                    <br />
                    ¿Para el periodo fiscal a declarar se encuentra sujeto al régimen 
    RIMPE?</td>
                <td class='x41'>127</td>
                <td class='auto-style4' x:str='NO'>
                    <asp:Label ID="c127" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='auto-style7' style='mso-ignore: colspan;'>
                    <br />
                    ¿A cuál categoría del régimen RIMPE pertenece?</td>
                <td class='x41'>128</td>
                <td class='auto-style4' x:str='' style='border-right: 4px double #D9D9D9; border-bottom: 4px double #D9D9D9;'><span style='mso-spacerun: yes;'>
                    <asp:Label ID="c128" runat="server"></asp:Label>
                </span></td>
                <td class='auto-style6'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style32' style='mso-ignore: colspan;'>¿Requiere efectuar la declaración y pago del régimen RIMPE negocios populares cuyos ingresos 
    no superan los USD 20.000 y no provienen de actividades económicas 
    diferentes al régimen RIMPE?</td>
                <td class='auto-style33'>129</td>
                <td class='auto-style31' class='x70' x:str='NO' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c129" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style7' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>
                    <br />
                    Base imponible gravada del régimen RIMPE</td>
                <td colspan='3' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>197</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c197" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Impuesto a la Renta para Microempresas Pagado (ejercicio fiscal 2020 y 2021) (INFORMATIVO) /Impuesto a la Renta</td>
                <td rowspan='2' height='39' class='x64' style='height: 29.25pt;'>864</td>
                <td rowspan='2' height='36' class='auto-style3' x:num='0' style='border-bottom: 4px double #D9D9D9; height: 27pt;'>
                    <asp:Label ID="c864" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>del Régimen RIMPE a partir del ejercicio fiscal 2022</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='6' height='20' class='x56' style='mso-ignore: colspan; height: 15pt; overflow: hidden;'>Retenciones en la fuente que le realizaron en el ejercicio fiscal de actividades del Régimen 
    RIMPE - Negocios populares</td>
                <td class='x41'>865</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c865" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr style='mso-height-source: userset;'>
                <td colspan='6' class='auto-style34' style='mso-ignore: colspan;'>Crédito tributario Régimen Impositivo para Microempresas (ejercicio fiscal 2020 y 2020) /Régimen RIMPE<span style='mso-spacerun: yes;'> </span>Negocios populares a partir del ejercicio fiscal 2022</td>
                <td class='auto-style35'>866</td>
                <td class='auto-style36' x:num='0' style='border-bottom: 4px double #D9D9D9;'>
                    <asp:Label ID="c866" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='auto-style37' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='4' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>
                    <br />
                    (=) Impuesto a pagar régimen RIMPE - Negocios populares</td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x52'>867</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c867" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>IMPUESTO A LA RENTA A PAGAR</td>
                <td colspan='3' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x47'>868</td>
                <td class='x46' align='right' x:num='154.90'>
                    <asp:Label ID="c868" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='3' height='20' class='x34' style='mso-ignore: colspan; height: 15pt;'>SALDO A FAVOR DEL CONTRIBUYENTE</td>
                <td colspan='3' class='x35' style='mso-ignore: colspan;'></td>
                <td class='x47'>869</td>
                <td class='x46' align='right' x:num='0'>
                    <asp:Label ID="c869" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x35' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Anticipo de impuesto a la Renta (Voluntario y sugerido a partir del 2020)</td>
                <td class='x56'></td>
                <td class='x41'>880</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c880" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(-) Exoneraciones y rebajas al anticipo</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>881</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c881" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>(+) Otros conceptos</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>882</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c882" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='auto-style7' style='mso-ignore: colspan;'>ANTICIPO DETERMINADO POR EL CONTRIBUYENTE PARA EL PRÓXIMO AÑO </td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='auto-style7' style='mso-ignore: colspan;'>Anticipo a pagar</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Primera cuota</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>871</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c871" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Segunda cuota</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>872</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c872" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='5' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Saldo a liquidarse en declaración próximo año</td>
                <td class='x56'>&nbsp;</td>
                <td class='x41'>873</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c873" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Pago previo</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>890</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c890" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Interes</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>897</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c897" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Impuesto</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>898</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c898" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Multa</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>899</td>
                <td class='x33' align='right' x:num='0'>
                    <asp:Label ID="c899" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='10' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>TOTAL IMPUESTO A PAGAR</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>902</td>
                <td class='x33' align='right' x:num='154.90'>
                    <asp:Label ID="c902" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td colspan='2' height='20' class='x56' style='mso-ignore: colspan; height: 15pt;'>Interes por mora</td>
                <td colspan='4' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>903</td>
                <td class='auto-style1'>
                    <asp:TextBox ID="c903" runat="server" Width="50px" Style="text-align: right"></asp:TextBox>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>Multa</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>904</td>
                <td class='auto-style1'>
                    <asp:Label ID="c904" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <tr height='20' style='mso-height-source: userset; height: 15pt'>
                <td height='20' class='x56' style='height: 15pt;'>TOTAL PAGADO</td>
                <td colspan='5' class='x56' style='mso-ignore: colspan;'></td>
                <td class='x41'>999</td>
                <td class='x33' align='right' x:num='154.90'>
                    <asp:Label ID="c999" runat="server"></asp:Label>
                </td>
                <td colspan='2' class='x56' style='mso-ignore: colspan;'></td>
            </tr>
            <![if supportMisalignedColumns]>
 <tr height='20' style='mso-height-source: userset; height: 15pt'>
     <td height='20' class='x56' style='height: 15pt;'>Número de empleados bajo relación de dependencia</td>
     <td colspan='5' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
     <td class='x41'>6005</td>
     <td class='x33' align='right' x:num='154.90'>
         <asp:Label ID="c6005" runat="server"></asp:Label>
     </td>
     <td colspan='2' class='x56' style='mso-ignore: colspan;'>&nbsp;</td>
 </tr>
            <![endif]>
        </table>
        </div>
    </form>
</body>
</html>
